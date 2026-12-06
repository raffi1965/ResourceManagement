using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.Agents;

namespace ResourceManager.Infrastructure;

public static class WorkflowRegistrationExtension
{

    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow("Workflow_Sequential", (sp, name) =>
        {
            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent);
            var orderAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);
            var refundAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.VacancyAgent);

            var workflow = AgentWorkflowBuilder
                .BuildSequential(name, triageAgent, orderAgent, refundAgent);

            return workflow;

        }).AddAsAIAgent();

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

        }).AddAsAIAgent();
    }
}
