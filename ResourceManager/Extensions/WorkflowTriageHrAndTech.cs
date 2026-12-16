using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.Models;

namespace ResourceManager.Extensions;

public static class WorkflowTriageHrAndTech
{
    public static void AddWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow(agentsEnum.Workflow_TriageRouting, (sp, name) =>
        {
            var triageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TriageAgent);
            var hrBinding = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent).BindAsExecutor(new AIAgentHostOptions());
            var techBinding = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent).BindAsExecutor(new AIAgentHostOptions());

            var dispatcher = new TriageDispatcherExecutor("Dispatcher", triageAgent, hrBinding.Id, techBinding.Id);

            return new WorkflowBuilder(dispatcher)
             .WithName(name)
             .AddEdge(dispatcher, hrBinding)
             .AddEdge(dispatcher, techBinding)
             .WithOutputFrom(hrBinding, techBinding)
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
