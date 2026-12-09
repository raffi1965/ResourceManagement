using System.ClientModel;
using System.ClientModel.Primitives;
using Azure.Storage.Blobs;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;
using OpenAI;
using ResourceManager.Agents;
using ResourceManager.AgentTools.Employee;

namespace ResourceManager.Infrastructure;

public static class AgentRegistrationExtension
{
    public static void RegisterChatClient(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        (var azureOpernAiKey, Uri chatCompletionEndpoint, var deployedModel, var embeddingModel, var tenantId) = ConfigOptions.GetAzureAIOptions(configuration);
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

        builder.AddAIAgent(agentsEnum.TriageAgent, (sp, name) =>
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

        builder.AddAIAgent(agentsEnum.VacancyAgent, (sp, name) =>
        {
            var chat = sp.GetRequiredService<IChatClient>();
            return new ChatClientAgent(
                chatClient: chat,
                instructions:
                    """
                    You are a job vacancy specialist. 
                    """,
                name: name,
                description: "Handles job vacancy requests.",
                tools: [],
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
                            When the user asks for a person's resume or CV, call ReadEmployeePdf with the person's name only, 
                            For example:
                            "Tamsin Blackwood" is attached to blob name "Tamsin_Blackwood.pdf".
                            "Marco Fusilli" is attached to blob name "Marco_Fusilli.pdf".
                            "Reginald Fox-Hamilton" is attached to blob name "Reginald_Fox-Hamilton.pdf".
                            Do not invent a file name.
                            ReadEmployeePdf returns structured JSON (name, contact, skills, experience, education). Relay or summarize that data for the user.
                            If the tool returns null, say nobody matched and list available names from ListEmployeePdfs when helpful.
                            Use the available tools only.
                            """,
                        Tools = [.. employeeTools.GetTools()],
                        MaxOutputTokens = 500,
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
                            You are an summarizer agent.
                            You summarize responses from previous agents. You do not answer domain questions yourself. You only summarize.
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
            var chat = sp.GetRequiredService<IChatClient>();
            var employeeTools = sp.GetRequiredService<EmployeeTools>();

            var salaryAgent = new ChatClientAgent(
                chatClient: chat,
                new ChatClientAgentOptions
                {
                    Name = name,
                    ChatOptions = new ChatOptions
                    {
                        Instructions =
                            """
                            You are a salary approval specialist.
                            When the user asks to approve a salary raise or salary request for an employee. 
                            Call the ApproveSalary tool for the employee identified in the structured resume.
                            Only call ApproveSalary when the request clearly identifies an employee and the resume data.
                            If the employee or the resume data is missing or unclear, do not call the tool; ask the user for the missing information instead.
                            Never invent or guess employee details, and never approve a salary without an explicit request from the user.
                            Use the available tools only.
                            """,
                        Tools = [new ApprovalRequiredAIFunction(AIFunctionFactory.Create(employeeTools.ApproveSalary))],
                        MaxOutputTokens = 5000,
                        TopK = 3,
                        Temperature = (float?)0.3,
                    },
                    AIContextProviders = [],
                    ChatHistoryProvider = null,
                    EnableMessageInjection = true,
                    WarnOnChatHistoryProviderConflict = true,
                })
                .AsBuilder()
                .UseToolApproval(new ToolApprovalAgentOptions
                {
                    AutoApprovalRules = new List<Func<ToolAutoApprovalRuleContext, ValueTask<bool>>>
                    {
                       //ctx => ValueTask.FromResult(string.Equals(ctx.FunctionCallContent.Name, nameof(EmployeeTools.ApproveSalary), StringComparison.Ordinal))
                    },
                })
                .Build();

            return salaryAgent;
        })
        .WithInMemorySessionStore(withIsolation: false);
    }
}

