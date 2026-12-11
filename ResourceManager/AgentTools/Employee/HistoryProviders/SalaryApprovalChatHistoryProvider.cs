using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ResourceManager.AgentTools.Employee.HistoryProviders;

public sealed class SalaryApprovalChatHistoryProvider
{
    private readonly string cosmosDbConnectionString;
    private readonly string databaseName;
    private readonly string containerName;
    private readonly string tenantId;

    public SalaryApprovalChatHistoryProvider(string cosmosDbConnectionString, string databaseName, string containerName, string tenantId)
    {
        ArgumentNullException.ThrowIfNull(cosmosDbConnectionString, nameof(cosmosDbConnectionString));
        ArgumentNullException.ThrowIfNull(databaseName, nameof(databaseName));
        ArgumentNullException.ThrowIfNull(containerName, nameof(containerName));
        ArgumentNullException.ThrowIfNull(tenantId, nameof(tenantId));

        this.cosmosDbConnectionString = cosmosDbConnectionString;
        this.databaseName = databaseName;
        this.containerName = containerName;
        this.tenantId = tenantId;
    }

    public ChatHistoryProvider GetWeatherChatHistoryProvider(string userId, string? conversationId = null)
    {
        var cosmosProvider = new CosmosChatHistoryProvider(
            connectionString: cosmosDbConnectionString,
            databaseId: databaseName,
            containerId: containerName,
            stateInitializer: session =>
            {
                return new CosmosChatHistoryProvider.State(
                    conversationId: string.IsNullOrWhiteSpace(conversationId) ? Guid.NewGuid().ToString() : conversationId,
                    tenantId: tenantId,
                    userId: userId
                );
            }
        );

        return new ClientManagedHistoryAuditProvider(cosmosProvider);
    }

    /// <summary>
    /// Persists conversation turns to the inner provider without replaying stored messages on top of
    /// client-managed histories (such as AG-UI, which sends full message history and approval resume payloads).
    /// </summary>
    private sealed class ClientManagedHistoryAuditProvider(ChatHistoryProvider inner) : ChatHistoryProvider
    {
        protected override ValueTask<IEnumerable<ChatMessage>> InvokingCoreAsync(InvokingContext context, CancellationToken cancellationToken = default)
        {
            return new ValueTask<IEnumerable<ChatMessage>>(context.RequestMessages);
        }

        protected override ValueTask InvokedCoreAsync(InvokedContext context, CancellationToken cancellationToken = default)
        {
            return inner.InvokedAsync(context, cancellationToken);
        }
    }
}
