using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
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
                                   EmitAgentUpdateEvents = false,
                                   EmitAgentResponseEvents = false,
                               });

            var salary = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_SalaryApproval).BindAsExecutor(new AIAgentHostOptions());
            var department = sp.GetRequiredKeyedService<Workflow>(agentsEnum.Workflow_DepartmentRouting).BindAsExecutor("department_workflow");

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

            return new HideInternalAgentsAgent(new WorkflowSalaryApprovalExtension.WorkflowApprovalResumeAgent(workflowAgent),
                                               agentsEnum.RootClassifierAgent, agentsEnum.DepartmentAgent);
        })
        .WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(), configureIsolation: options => options.AllowMissingIsolationKey = true);
    }

    internal sealed class HideInternalAgentsAgent(AIAgent innerAgent, params string[] hiddenAuthors) : DelegatingAIAgent(innerAgent)
    {
        private bool IsHidden(string? author) => author is not null && hiddenAuthors.Contains(author, StringComparer.OrdinalIgnoreCase);

        protected override async Task<AgentResponse> RunCoreAsync(
            IEnumerable<ChatMessage> messages, AgentSession? session = null, AgentRunOptions? options = null, CancellationToken cancellationToken = default)
        {
            var response = await base.RunCoreAsync(messages, session, options, cancellationToken).ConfigureAwait(false);

            response.Messages = [.. response.Messages.Where(m => !IsHidden(m.AuthorName))];
            
            return response;
        }

        protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(
            IEnumerable<ChatMessage> messages, AgentSession? session = null, AgentRunOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var update in base.RunCoreStreamingAsync(messages, session, options, cancellationToken).ConfigureAwait(false))
            {
                if (!IsHidden(update.AuthorName))
                {
                    yield return update;
                }
            }
        }
    }
}


