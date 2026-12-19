using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ResourceManager.Executors;

/// <summary>
/// Drops output authored by internal routing agents (classifier / department router) so their JSON decisions never
/// reach the chat, regardless of which workflow event path carried them.
/// </summary>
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
