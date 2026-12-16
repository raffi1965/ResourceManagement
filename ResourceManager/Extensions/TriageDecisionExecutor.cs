using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.Models;

namespace ResourceManager.Extensions;

/// <summary>
/// Dispatcher: asks the triage agent which specialist should handle the request, then forwards the
/// user's messages and a <see cref="TurnToken"/> directly to the chosen specialist executor.
/// </summary>
public class TriageDispatcherExecutor(string id, AIAgent triageAgent, string hrExecutorId, string techExecutorId)
    : ChatProtocolExecutor(id, new ChatProtocolExecutorOptions())
{
    protected override async ValueTask TakeTurnAsync(List<ChatMessage> messages, IWorkflowContext context, bool? emitEvents, CancellationToken cancellationToken = default)
    {
        var response = await triageAgent.RunAsync<TriageDecision>(messages, cancellationToken: cancellationToken);
        var decision = response.Result
            ?? throw new InvalidOperationException("Triage agent did not return a valid routing decision.");

        var targetId = string.Equals(decision.TargetAgent?.Trim(), "hragent", StringComparison.OrdinalIgnoreCase)
            ? hrExecutorId
            : techExecutorId; // default route

        await context.SendMessageAsync(messages, targetId, cancellationToken);
        await context.SendMessageAsync(new TurnToken(emitEvents: true), targetId, cancellationToken);
    }
}
