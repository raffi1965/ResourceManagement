using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.Models;

namespace ResourceManager.Executors;

/// <summary>
/// Parses the root classifier's JSON decision and forwards the user's request (plus a <see cref="TurnToken"/>)
/// to either the salary approval branch or the department branch.
/// </summary>
[SendsMessage(typeof(List<ChatMessage>))]
[SendsMessage(typeof(TurnToken))]
public class RootDispatcherExecutor(string salaryExecutorId, string departmentExecutorId)
    : Executor<List<ChatMessage>>(id: "root_dispatcher"), IResettableExecutor
{
    public override async ValueTask HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var lastUserText = messages.LastOrDefault(m => m.Role == ChatRole.User && !string.IsNullOrWhiteSpace(m.Text))?.Text;
        if (lastUserText is not null)
        {
            _userText = lastUserText;
        }

        var decisionMessage = messages.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text));
        if (decisionMessage is null)
        {
            return;
        }

        var decision = JsonSerializer.Deserialize<RootDispatcherDecision>(decisionMessage.Text)!;

        var targetId = decision.TargetAgent?.Trim().ToLowerInvariant() switch
        {
            "salary" => salaryExecutorId,
            "department" => departmentExecutorId,
            _ => throw new InvalidOperationException($"Unknown root target '{decision.TargetAgent}'."),
        };

        var userText = _userText ?? decision.Summary;

        _userText = null;

        await context.SendMessageAsync(new List<ChatMessage> { new(ChatRole.User, userText) }, targetId, cancellationToken);
        await context.SendMessageAsync(new TurnToken(emitEvents: true), targetId, cancellationToken);
    }

    private string? _userText;

    public ValueTask ResetAsync()
    {
        _userText = null;
        return default;
    }
}
