using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;

namespace ResourceManager.Extensions;

public static class WorkflowTriageHrAndTech
{
    public static void AddWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow(agentsEnum.TriageAgent, (sp, name) =>
        {
            var hrAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent);
            var techAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent);

            var workflow = AgentWorkflowBuilder.BuildConcurrent(name, [hrAgent, techAgent]);
            
            return workflow;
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
