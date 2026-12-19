using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;

namespace ResourceManager.Extensions;

public static class WorkflowRootDispetcherExtension
{
    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddAIAgent(agentsEnum.RootDispatcherAgent, (sp, name) =>
        {
            var workflowSalaryApprovalAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_SalaryApproval);
            var workflowTriageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_DepartmentRouting);

            var workflow = AgentWorkflowBuilder.BuildConcurrent([workflowSalaryApprovalAgent, workflowTriageAgent]);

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
