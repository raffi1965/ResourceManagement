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

        builder.AddWorkflow(agentsEnum.Workflow_SalaryApproval, (sp, name) =>
        {
            var hostOptions = new AIAgentHostOptions { EmitAgentUpdateEvents = true };

            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent);
            var employeeAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);
            var salaryApproverAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.SalaryApproverAgent);

            return AgentWorkflowBuilder.BuildSequential(name, triageAgent, employeeAgent, salaryApproverAgent);

        });

        builder.AddWorkflow(agentsEnum.Workflow_GroupChat, (sp, name) =>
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
