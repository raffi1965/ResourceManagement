using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee;

namespace ResourceManager.Extensions;

public static class WorkflowRegistrationExtension
{
    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

#pragma warning disable MAAI001
        // DevUI's workflow view renders human input only for RequestPort requests (response.request_info.requested);
        // it ignores tool approvals (response.function_approval.requested). So the approval is a RequestPort step here.
        builder.AddWorkflow("SalaryApproval_Workflow", (sp, name) =>
        {
            var hostOptions = new AIAgentHostOptions { EmitAgentUpdateEvents = true };

            var triage = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent).BindAsExecutor(hostOptions);
            var employee = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent).BindAsExecutor(hostOptions);
            var summarize = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.SummariserAgent).BindAsExecutor(hostOptions);

            var gate = new SalaryApprovalGateExecutor();
            var approvalPort = RequestPort.Create<SalaryApprovalRequest, SalaryApprovalDecision>("SalaryApprovalPort");
            var decision = new SalaryDecisionExecutor(sp.GetRequiredService<EmployeeTools>());

            return new WorkflowBuilder(triage)
                .AddEdge(triage, employee)
                .AddEdge(employee, summarize)
                .AddEdge(summarize, gate)
                .AddEdge(gate, approvalPort)
                .AddEdge(approvalPort, decision)
                .WithOutputFrom(decision)
                .WithName(name)
                .Build();
        });

        // Tool-approval variant (ApprovalRequiredAIFunction on the approver agent). Works through the agent entity in DevUI.
        builder.AddWorkflow("SalaryApproval2_Workflow", (sp, name) =>
        {
            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent);
            var employeeAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);
            var summarizeAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.SummariserAgent);
            var salaryApproverAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.SalaryApproverAgent);

            // BuildSequential binds agents with default host options, which swallows tool-approval requests.
            // Bind explicitly so ApprovalRequiredAIFunction requests surface to the workflow host (DevUI).
            var hostOptions = new AIAgentHostOptions
            {
                EmitAgentUpdateEvents = true,
                InterceptUserInputRequests = true
            };

            var triage = triageAgent.BindAsExecutor(hostOptions);
            var employee = employeeAgent.BindAsExecutor(hostOptions);
            var summarize = summarizeAgent.BindAsExecutor(hostOptions);
            var approver = salaryApproverAgent.BindAsExecutor(hostOptions);

            return new WorkflowBuilder(triage)
                .AddEdge(triage, employee)
                .AddEdge(employee, summarize)
                .AddEdge(summarize, approver)
                .WithOutputFrom(approver)
                .WithName(name)
                .Build();

        })
        .AddAsAIAgent(new WorkflowAgentOptions
        {
            Name = "SalaryApproval2_Workflow_Agent",
            Description = "Sequential salary approval workflow exposed as an agent for DevUI HITL approval.",
            IncludeWorkflowOutputsInResponse = true
        })
        .WithInMemorySessionStore(options => options.AllowMissingIsolationKey = true);
#pragma warning restore MAAI001
        
        builder.AddWorkflow("Workflow_GroupChat", (sp, name) =>
        {
            
            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent);
            var orderAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);
            var refundAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.VacancyAgent);

            // Group chat
            var workflow = AgentWorkflowBuilder
                .CreateGroupChatBuilderWith(agents =>
                    new RoundRobinGroupChatManager(agents)
                    {
                        MaximumIterationCount = 3  // One turn per agent (Triage, Resume, Vacancy)
                    })
                .AddParticipants(triageAgent, orderAgent, refundAgent)
                .WithName(name)
                .WithDescription("An order and refund workflow that routes requests to the correct specialist agent and handles multi-turn conversations until resolution.")
                .Build();

            return workflow;

        });
    }
}
