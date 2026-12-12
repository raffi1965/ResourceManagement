using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.HistoryProviders;

namespace ResourceManager.Extensions;

public static class WorkflowRegistrationExtension
{
    public static void BuildWorkflow(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        var agentsEnum = new AgentsEnum();

        builder.AddWorkflow(agentsEnum.Workflow_SalaryApproval, (sp, name) =>
        {
            var employeeAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);
            var salaryApproverAgent = sp.GetRequiredKeyedService<AIAgent>(agentsEnum.SalaryApproverAgent);

            return AgentWorkflowBuilder.BuildSequential(name, employeeAgent, salaryApproverAgent);
        });

        builder.AddAIAgent(agentsEnum.Workflow_SalaryApproval, (sp, name) =>
        {
            var workflow = sp.GetRequiredKeyedService<Workflow>(name);
            var workflowAgent = workflow.AsAIAgent(new WorkflowAgentOptions
            {
                Name = name,
                Description = "Sequential salary approval workflow with human-in-the-loop tool approval."
            });

            return new WorkflowApprovalResumeAgent(workflowAgent);

        }).WithSessionStore((sp, _) => sp.GetRequiredService<CosmosAgentSessionStore>(),
                                       configureIsolation: options => options.AllowMissingIsolationKey = true);
    }



    /// <summary>
    /// Adapts AG-UI tool-approval resume payloads for a checkpointed workflow agent.
    /// AG-UI sends the full prior conversation history alongside the decoded <see cref="Microsoft.Extensions.AI.ToolApprovalResponseContent"/>;
    /// forwarding only the approval responses and preparing checkpoint recovery resumes the paused agent
    /// without re-running upstream workflow agents or triggering a duplicate approval prompt.
    /// </summary>
    private sealed class WorkflowApprovalResumeAgent(AIAgent innerAgent) : DelegatingAIAgent(innerAgent)
    {
        protected override Task<AgentResponse> RunCoreAsync(
            IEnumerable<ChatMessage> messages,
            AgentSession? session = null,
            AgentRunOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var prepared = PrepareForApprovalResume(messages, session);
            return base.RunCoreAsync(prepared, session, options, cancellationToken);
        }

        private static IEnumerable<ChatMessage> PrepareForApprovalResume(IEnumerable<ChatMessage> messages, AgentSession? session)
        {
            var messageList = messages as IList<ChatMessage> ?? [.. messages];
            var approvalResponses = messageList
                                              .SelectMany(m => m.Contents)
                                              .OfType<ToolApprovalResponseContent>()
                                              .Cast<AIContent>()
                                              .ToList();

            if (approvalResponses.Count == 0) return messageList;

            session?.GetService<WorkflowSessionCheckpointRecovery>()?.TryPrepare();

            return [new ChatMessage(ChatRole.User, approvalResponses)];
        }

        protected override IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(
            IEnumerable<ChatMessage> messages,
            AgentSession? session = null,
            AgentRunOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var prepared = PrepareForApprovalResume(messages, session);

            return base.RunCoreStreamingAsync(prepared, session, options, cancellationToken);
        }

     
    }
}
