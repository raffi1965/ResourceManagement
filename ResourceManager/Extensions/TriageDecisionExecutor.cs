using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.Models;

namespace ResourceManager.Extensions;

public class TriageDecisionExecutor() : Executor<List<ChatMessage>, TriageDecision>(id: "parse-triage")
{
    public override ValueTask<TriageDecision> HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var json = messages.LastOrDefault(m => m.Role == ChatRole.Assistant)?.Text;

        var decision = JsonSerializer.Deserialize<TriageDecision>(json!);

        return ValueTask.FromResult(decision!);
    }

    public Func<object?, bool> GetCondition(string expectedResult) =>
                                detectionResult => detectionResult is TriageDecision result &&
                                string.Equals(result.TargetAgent?.Trim(), expectedResult, StringComparison.OrdinalIgnoreCase);
}
