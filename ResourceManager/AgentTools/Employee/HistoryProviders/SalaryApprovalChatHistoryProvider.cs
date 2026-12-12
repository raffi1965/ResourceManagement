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

    public ChatHistoryProvider GetChatHistoryProvider(string userId, string? conversationId = null)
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

        return cosmosProvider;
    }
}
