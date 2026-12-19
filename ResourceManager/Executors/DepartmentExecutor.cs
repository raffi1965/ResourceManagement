using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.Models;

namespace ResourceManager.Executors;

/// <summary>
/// Parses the triage agent's JSON decision and sends the request (plus a <see cref="TurnToken"/>, which agent
/// executors need to start processing) directly to the chosen agent executor.
/// </summary>
[SendsMessage(typeof(List<ChatMessage>))]
[SendsMessage(typeof(TurnToken))]
public class DepartmentExecutor(string hrExecutorId, string techExecutorId): Executor<List<ChatMessage>>(id: "triage_workflow"), IResettableExecutor
{
    public override async ValueTask HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var decisionMessage = messages.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text)) ?? 
                                        throw new InvalidOperationException("Department output contains no assistant message with JSON. Roles received: " +
                                        string.Join(", ", messages.Select(m => m.Role.Value)));

        var decision = JsonSerializer.Deserialize<DepartmentDecision>(decisionMessage.Text)!;

        var targetId = decision.TargetAgent?.Trim().ToLowerInvariant() switch
        {
            "hr" => hrExecutorId,
            "tech" => techExecutorId,
            _ => throw new InvalidOperationException($"Unknown department target '{decision.TargetAgent}'."),
        };

        // The department agent only emits its own JSON reply, so hand the routed agent the summary as a user request.
        await context.SendMessageAsync(new List<ChatMessage> { new(ChatRole.User, decision.Summary) }, targetId, cancellationToken);
        await context.SendMessageAsync(new TurnToken(emitEvents: true), targetId, cancellationToken);
    }

    public ValueTask ResetAsync() => default;
}
