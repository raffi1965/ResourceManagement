using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.Executors;

namespace ResourceManager.Extensions;

public static class WorkflowRootDispatcherExtension
{
    public static void BuildWorkflow(WebApplicationBuilder builder)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddAIAgent(agentsEnum.RootDispatcherAgent, (sp, name) =>
        {
            var classifier = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.RootClassifierAgent)
                               .BindAsExecutor(new AIAgentHostOptions
                               {
                                   // The classifier's JSON decision is internal routing data; keep it out of the chat stream.
                                   EmitAgentUpdateEvents = false,
                                   EmitAgentResponseEvents = false,
                               });

            // Existing salary approval agent, consumed unchanged.
            var salary = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_SalaryApproval)
                           .BindAsExecutor(new AIAgentHostOptions());

            // Existing department workflow (DepartmentAgent -> HR | Tech) bound as a sub-workflow.
            var department = sp.GetRequiredKeyedService<Workflow>(agentsEnum.Workflow_DepartmentRouting)
                               .BindAsExecutor("department_workflow");

            var rootExecutor = new RootDispatcherExecutor(salary.Id, department.Id);
            var response = new AgentResponseExecutor();

            var workflow = new WorkflowBuilder(classifier)
                .WithName(agentsEnum.Workflow_RootDispatcher)
                .AddEdge(classifier, rootExecutor)
                .AddEdge(rootExecutor, salary)
                .AddEdge(rootExecutor, department)
                .AddEdge(salary, response)
                .AddEdge(department, response)
                .WithOutputFrom(response)
                .Build();

            var workflowAgent = workflow.AsAIAgent(new WorkflowAgentOptions
            {
                Name = name,
                Description = "Routes requests to salary approval or department (HR/Tech) workflows."
            });

            // Resume the paused workflow on tool-approval responses instead of re-running classifier and salary steps.
            return new HideInternalAgentsAgent(
                new WorkflowSalaryApprovalExtension.WorkflowApprovalResumeAgent(workflowAgent),
                agentsEnum.RootClassifierAgent, agentsEnum.DepartmentAgent);
        }).WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(),
                    configureIsolation: options => options.AllowMissingIsolationKey = true);
    }
}
