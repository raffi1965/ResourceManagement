using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.Models;

namespace ResourceManager.Extensions;

/// <summary>
/// Parses the triage agent's JSON decision and sends the request (plus a <see cref="TurnToken"/>, which agent
/// executors need to start processing) directly to the chosen agent executor.
/// </summary>
[SendsMessage(typeof(List<ChatMessage>))]
[SendsMessage(typeof(TurnToken))]
public class TriageDecisionExecutor(string hrExecutorId, string techExecutorId)
    : Executor<List<ChatMessage>>(id: "triage_workflow"), IResettableExecutor
{
    public override async ValueTask HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var decisionMessage = messages.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text))
            ?? throw new InvalidOperationException(
                "Triage output contains no assistant message with JSON. Roles received: " +
                string.Join(", ", messages.Select(m => m.Role.Value)));

        var decision = JsonSerializer.Deserialize<TriageDecision>(decisionMessage.Text)!;

        var targetId = decision.TargetAgent?.Trim().ToLowerInvariant() switch
        {
            "hr" => hrExecutorId,
            "tech" => techExecutorId,
            _ => throw new InvalidOperationException($"Unknown triage target '{decision.TargetAgent}'."),
        };

        // The triage agent only emits its own JSON reply, so hand the routed agent the summary as a user request.
        await context.SendMessageAsync(new List<ChatMessage> { new(ChatRole.User, decision.Summary) }, targetId, cancellationToken);
        await context.SendMessageAsync(new TurnToken(emitEvents: true), targetId, cancellationToken);
    }

    // Stateless: lets the workflow be reused across runs/turns.
    public ValueTask ResetAsync() => default;
}
