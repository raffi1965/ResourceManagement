using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace ResourceManager.Executors;

/// <summary>
/// Terminal executor of the triage workflow. Agent-host executors only forward their reply to downstream executors
/// and never yield workflow output themselves, so this one yields it (the returned value is emitted as output).
/// </summary>
public class FinalResponseExecutor() : Executor<List<ChatMessage>, List<ChatMessage>>(id: "final_response"), IResettableExecutor
{
    public override ValueTask<List<ChatMessage>> HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
                                => ValueTask.FromResult(messages.Where(m => m.Role == ChatRole.Assistant).ToList());

    public ValueTask ResetAsync() => default;
}
