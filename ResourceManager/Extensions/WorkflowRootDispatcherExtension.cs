using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;

namespace ResourceManager.Extensions;

public static class WorkflowRootDispatcherExtension
{
    public static void BuildWorkflow(WebApplicationBuilder builder)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddAIAgent(agentsEnum.RootDispatcherAgent, (sp, name) =>
        {
            var workflowSalaryApprovalAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_SalaryApproval).BindAsExecutor();
            var workflowTriageAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_DepartmentRouting).BindAsExecutor();

            //var rootDispatcherExecutor = new RootDispatcherExecutor(workflowSalaryApprovalAgent.Id, workflowTriageAgent.Id);



        }).WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(),
                    configureIsolation: options => options.AllowMissingIsolationKey = true);
    }
}
