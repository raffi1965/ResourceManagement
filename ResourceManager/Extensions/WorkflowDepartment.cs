using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.Executors;

namespace ResourceManager.Extensions;

public static class WorkflowDepartment
{
    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow(agentsEnum.Workflow_DepartmentRouting, (sp, name) =>
        {
            var departmentAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.DepartmentAgent).BindAsExecutor(new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
            });

            var hrAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent).BindAsExecutor(new AIAgentHostOptions());
            var techAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent).BindAsExecutor(new AIAgentHostOptions());

            var departmentExecutor = new DepartmentExecutor(hrAgent.Id, techAgent.Id);
            var agentResponse = new AgentResponseExecutor();

            // The dispatcher picks the target itself (SendMessageAsync with targetId), so the edges are unconditional.
            return new WorkflowBuilder(departmentAgent)
                            .WithName(name)
                            .AddEdge(departmentAgent, departmentExecutor)
                            .AddEdge(departmentExecutor, hrAgent)
                            .AddEdge(departmentExecutor, techAgent)
                            .AddEdge(hrAgent, agentResponse)
                            .AddEdge(techAgent, agentResponse)
                            .WithOutputFrom(agentResponse)
                            .Build();
        });
    }

    // public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    // {
    //     var agentsEnum = new AgentsEnum();

    //     builder.AddAIAgent(agentsEnum.Workflow_DepartmentRouting, (sp, name) =>
    //     {
    //         var hrAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.HrAgent);
    //         var techAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.TechAgent);

    //         var workflow = AgentWorkflowBuilder.BuildConcurrent(name, [hrAgent, techAgent]);

    //         var workflowAgent = workflow.AsAIAgent(new WorkflowAgentOptions
    //         {
    //             Name = name,
    //             Description = "Concurrent triage workflow to route to HR or Tech agents."
    //         });

    //         return workflowAgent;

    //     }).WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(),
    //                 configureIsolation: options => options.AllowMissingIsolationKey = true);
    // }

}
