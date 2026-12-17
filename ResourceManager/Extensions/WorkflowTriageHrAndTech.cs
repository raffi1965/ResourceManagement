using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.Executors;

namespace ResourceManager.Extensions;

public static class WorkflowTriageHrAndTech
{
    public static void AddWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow(agentsEnum.Workflow_TriageRouting, (sp, name) =>
        {
            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.DepartmentAgent).BindAsExecutor(new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
            });

            var hrAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent).BindAsExecutor(new AIAgentHostOptions());
            var techAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent).BindAsExecutor(new AIAgentHostOptions());

            var finalResponse = new FinalResponseExecutor();
            var dispatcherExecutor = new TriageDecisionExecutor(hrAgent.Id, techAgent.Id);

            // The dispatcher picks the target itself (SendMessageAsync with targetId), so the edges are unconditional.
            return new WorkflowBuilder(triageAgent)
                            .WithName(name)
                            .AddEdge(triageAgent, dispatcherExecutor)
                            .AddEdge(dispatcherExecutor, hrAgent)
                            .AddEdge(dispatcherExecutor, techAgent)
                            .AddEdge(hrAgent, finalResponse)
                            .AddEdge(techAgent, finalResponse)
                            .WithOutputFrom(finalResponse)
                            .Build();
        });
    }

    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddAIAgent(agentsEnum.Workflow_TriageAgent, (sp, name) =>
        {
            var hrAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent);
            var techAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent);

            var workflow = AgentWorkflowBuilder.BuildConcurrent(name, [hrAgent, techAgent]);

            var workflowAgent = workflow.AsAIAgent(new WorkflowAgentOptions
            {
                Name = name,
                Description = "Concurrent triage workflow to route to HR or Tech agents."
            });

            return workflowAgent;

        }).WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(),
                    configureIsolation: options => options.AllowMissingIsolationKey = true);
    }

}
