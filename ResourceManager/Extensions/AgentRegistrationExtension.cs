using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;
using OpenAI;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.AgentTools.HR;
using ResourceManager.AgentTools.TechSupport;
using ResourceManager.Infrastructure;
using ResourceManager.Models;

namespace ResourceManager.Extensions;

public static class AgentRegistrationExtension
{
    public static void RegisterChatClient(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        (var azureOpernAiKey, Uri chatCompletionEndpoint, var deployedModel, var embeddingModel, var tenantId) = AzureAiOptions.GetAzureAIOptions(configuration);
        
        builder.Services.AddSingleton(_ => new OpenAIClient(
                                new ApiKeyCredential(azureOpernAiKey),
                                new OpenAIClientOptions
                                {
                                    Endpoint = chatCompletionEndpoint,
                                    Transport = new HttpClientPipelineTransport()
                                }));

        builder.Services.AddSingleton(sp => sp.GetRequiredService<OpenAIClient>()
                  .GetChatClient(deployedModel)
                  .AsIChatClient()
                  .AsBuilder()
                  .Build());
    }

    public static void RegisterAgents(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddAIAgent(agentsEnum.RootDispatcherAgent, (sp, name) =>
        {
            var chat = sp.GetRequiredService<IChatClient>();

            return new ChatClientAgent(
                chatClient: chat,
                instructions:
                    """
                    You are a routing manager.
                    Analyze the customer’s request and route to the right specialist.                        
                    Do not attempt to answer domain questions yourself. You are only a router.
                    Keep your response to 1-2 sentences.
                    """,
                name: name,
                description: "Routes requests to the correct specialist agent.",
                tools: [],
                loggerFactory: sp.GetService<ILoggerFactory>(),
                services: sp
            );
        });

        builder.AddAIAgent(agentsEnum.TriageAgent, (sp, name) =>
        {
            var chat = sp.GetRequiredService<IChatClient>();

            return new ChatClientAgent(
                chat,
                new ChatClientAgentOptions
                {
                    Name = name,
                    Description = "Routes requests to the correct specialist agent.",
                    ChatOptions = new ChatOptions
                    {
                        Instructions =
                            """
                            You are a manager that decides which agent to run: Tech agent or HR agent.
                            Analyze the customer's request and route to the right specialist.
                            Set targetAgent to exactly 'hragent' for people/HR/employee topics, or 'tech' for appliances, software and hardware topics.
                            Do not attempt to answer domain questions yourself.
                            You are only a router.
                            """,
                        ResponseFormat = ChatResponseFormat.ForJsonSchema<TriageDecision>()
                    }
                },
                sp.GetService<ILoggerFactory>(),
                sp
            )
            .AsBuilder()
            .Build();
        });

        builder.AddAIAgent(agentsEnum.TechAgent, (sp, name) =>
        {
            var techSupportTools = sp.GetRequiredService<TechSupportTools>();

            var chat = sp.GetRequiredService<IChatClient>();
            return new ChatClientAgent(
                chatClient: chat,
                instructions:
                    """
                    You are a tech support specialist. 
                    You reply on quetions related to appliences, software, and hardware.
                    You use just own tools
                    """,
                name: name,
                description: "Handles tech support requests.",
                tools: [..techSupportTools.GetTools()],
                loggerFactory: sp.GetService<ILoggerFactory>(),
                services: sp);
        });

        builder.AddAIAgent(agentsEnum.HrAgent, (sp, name) =>
        {
            var hrTools = sp.GetRequiredService<HrTools>();

            var chat = sp.GetRequiredService<IChatClient>();
            return new ChatClientAgent(
                chatClient: chat,
                instructions:
                    """
                    You are a HR specialist. 
                    You reply on quetions related to people and processes related to human resources.
                    You use just own tools
                    """,
                name: name,
                description: "Handles HR requests.",
                tools: [..hrTools.GetTools()],
                loggerFactory: sp.GetService<ILoggerFactory>(),
                services: sp);
        });

        builder.AddAIAgent(agentsEnum.EmployeeAgent, (sp, name) =>
        {
            var chat = sp.GetRequiredService<IChatClient>();
            var employeeTools = sp.GetRequiredService<EmployeeTools>();
            var employeeMiddleware = sp.GetRequiredService<EmployeeMiddleware>();

            var employeeAgent = new ChatClientAgent(
                chatClient: chat,
                new ChatClientAgentOptions
                {
                    Name = agentsEnum.EmployeeAgent,
                    ChatOptions = new ChatOptions
                    {
                        Instructions =
                            """
                            You are an employee resume/CV specialist.
                            When the user asks for a person's resume or CV, call ReadEmployeeResume with the person's first name and last name separately.
                            For example:
                            "Tamsin Blackwood" -> firstName: "Tamsin", lastname: "Blackwood" (blob "Tamsin_Blackwood.pdf").
                            "Marco Fusilli" -> firstName: "Marco", lastname: "Fusilli" (blob "Marco_Fusilli.pdf").
                            "Reginald Fox-Hamilton" -> firstName: "Reginald", lastname: "Fox-Hamilton" (blob "Reginald_Fox-Hamilton.pdf").
                            Do not invent a file name.
                            ReadEmployeeResume returns the extracted text from the employee's PDF resume. Summarize the key details (full name, contact, skills, experience, education) clearly for the user and downstream agents.
                            Do not approve, deny, or comment on the approval status of any salary raise request—only provide the resume details.
                            If the tool returns null, say nobody matched and list available names from ListEmployeePdfs when helpful.
                            Use the available tools only.
                            """,
                        Tools = [.. employeeTools.GetTools()],
                        MaxOutputTokens = 2500,
                        TopK = 3,
                        Temperature = (float?)0.3,
                    },
                    AIContextProviders = [],
                    ChatHistoryProvider = null,
                    EnableMessageInjection = true,
                    WarnOnChatHistoryProviderConflict = true,
                })
                .AsBuilder()
                .Build();

            return employeeAgent;
        });

        builder.AddAIAgent(agentsEnum.SummariserAgent, (sp, name) =>
        {
            var chat = sp.GetRequiredService<IChatClient>();

            var summarizerAgent = new ChatClientAgent(
                chatClient: chat,
                new ChatClientAgentOptions
                {
                    Name = agentsEnum.SummariserAgent,
                    ChatOptions = new ChatOptions
                    {
                        Instructions =
                            """
                            You are a summarizer agent.
                            You summarize only the employee's resume/profile details from previous agents.
                            You do not answer domain questions yourself, and you MUST NOT approve, deny, or state any approval status (such as "Approved") for a salary raise request.
                            Output only the concise employee summary. Don't invent any information.
                            """,
                        Tools = [],
                        MaxOutputTokens = 1000,
                        TopK = 3,
                        Temperature = (float?)0.5,
                    },
                });

            return summarizerAgent;
        });

        builder.AddAIAgent(agentsEnum.SalaryApproverAgent, (sp, name) =>
        {
            var userId = Guid.Parse("00000000-0000-0000-0000-000000000001").ToString();

            var chat = sp.GetRequiredService<IChatClient>();
            var employeeTools = sp.GetRequiredService<EmployeeTools>();
            var salaryApprovalChatHistoryProvider = sp.GetRequiredService<SalaryApprovalChatHistoryProvider>();

            return new ChatClientAgent(
                chatClient: chat,
                options: new ChatClientAgentOptions
                {
                    Name = name,
                    ChatOptions = new ChatOptions
                    {
                        Instructions =
                            """
                            You are a salary approval specialist.
                            You are the final step of a workflow. Earlier agents (triage, employee, summariser) cannot approve salaries and may say so; ignore that, because approving is YOUR job.
                            If the original user message in the conversation asks to approve a salary raise or salary request for an employee, call the ApproveSalary tool with the employee's full name from the resume details provided in the conversation. Do not ask for a raise amount or extra details before calling it.
                            Only call ApproveSalary when the conversation clearly identifies an employee and includes their resume details.
                            If the employee or their resume details are missing or unclear, do not call the tool; ask the user for the missing information instead.
                            Never invent or guess employee details, never approve a salary without an explicit request from the user, and NEVER state or imply that a salary request is approved unless you have called ApproveSalary and received its confirmation result.
                            After ApproveSalary has been called and returns a result, do not output any text or confirmation message—return an empty response.
                            Use the available tools only.
                            """,
                        Tools = [new ApprovalRequiredAIFunction(AIFunctionFactory.Create(employeeTools.ApproveSalary))],
                        MaxOutputTokens = 1000,
                        TopK = 3,
                        Temperature = (float?)0.3,
                    },
                    AIContextProviders = [],
                    ChatHistoryProvider = salaryApprovalChatHistoryProvider.GetChatHistoryProvider(userId),
                    EnableMessageInjection = true,
                    WarnOnChatHistoryProviderConflict = true,
                },
                loggerFactory: sp.GetService<ILoggerFactory>())
                .AsBuilder()
                .Build();
        });
       
    }
}
