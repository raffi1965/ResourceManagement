using System.Net;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Azure.Cosmos;
using Newtonsoft.Json;

namespace ResourceManager.AgentTools.Employee.HistoryProviders;

/// <summary>
/// Persists serialized <see cref="AgentSession"/> state for AG-UI workflow hosts in Cosmos DB.
/// </summary>
public sealed class CosmosAgentSessionStore : AgentSessionStore
{
    private const string DocumentType = "AgentSession";
    private readonly Container _container;
    private readonly string _tenantId;

    public CosmosAgentSessionStore(string connectionString, string databaseId, string containerId, string tenantId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(containerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);

        _tenantId = tenantId;
        var client = new CosmosClient(connectionString);
        _container = client.GetContainer(databaseId, containerId);
    }

    public override async ValueTask SaveSessionAsync(
        AIAgent agent,
        AgentSessionStoreKey key,
        AgentSession session,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(session);

        var agentId = ResolveAgentId(key);
        var partitionKey = BuildPartitionKey(key.SessionId, agentId);
        var documentId = BuildDocumentId(agentId, key.SessionId);
        var serialized = await agent.SerializeSessionAsync(session, cancellationToken: cancellationToken).ConfigureAwait(false);

        var document = new CosmosAgentSessionDocument
        {
            Id = documentId,
            ConversationId = key.SessionId,
            Type = DocumentType,
            TenantId = _tenantId,
            UserId = agentId,
            SessionId = key.SessionId,
            AgentId = agentId,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            SessionState = serialized.GetRawText(),
        };

        try
        {
            await _container.UpsertItemAsync(document, partitionKey, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (CosmosException ex)
        {
            // The default exception view hides the real cause; surface status/sub-status and the service message.
            throw new InvalidOperationException(
                $"Cosmos upsert failed for document '{documentId}': {(int)ex.StatusCode} {ex.StatusCode} (sub-status {ex.SubStatusCode}). {ex.Message}",
                ex);
        }
    }

    public override async ValueTask<AgentSession?> GetSessionAsync(
        AIAgent agent,
        AgentSessionStoreKey key,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(key);

        var agentId = ResolveAgentId(key);
        var partitionKey = BuildPartitionKey(key.SessionId, agentId);
        var documentId = BuildDocumentId(agentId, key.SessionId);

        try
        {
            var response = await _container
                .ReadItemAsync<CosmosAgentSessionDocument>(documentId, partitionKey, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (string.IsNullOrEmpty(response.Resource.SessionState))
            {
                return null;
            }

            using var document = JsonDocument.Parse(response.Resource.SessionState);
            return await agent.DeserializeSessionAsync(document.RootElement, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public override async ValueTask DeleteSessionAsync(
        AIAgent agent,
        AgentSessionStoreKey key,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(key);

        var agentId = ResolveAgentId(key);
        var partitionKey = BuildPartitionKey(key.SessionId, agentId);
        var documentId = BuildDocumentId(agentId, key.SessionId);

        try
        {
            await _container.DeleteItemAsync<CosmosAgentSessionDocument>(documentId, partitionKey, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
        }
    }

    private PartitionKey BuildPartitionKey(string sessionId, string userId)
    {
        return new PartitionKeyBuilder()
            .Add(_tenantId)
            .Add(userId)
            .Add(sessionId)
            .Build();
    }

    private static string ResolveAgentId(AgentSessionStoreKey key)
    {
        if (key.Partitions != null && key.Partitions.TryGetValue(AgentSessionStoreKey.AgentIdPartitionName, out var agentId))
        {
            return agentId;
        }

        return "workflow";
    }

    private static string BuildDocumentId(string agentId, string sessionId)
    {
        return $"AgentSession_{agentId}_{sessionId}";
    }

    private sealed class CosmosAgentSessionDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("conversationId")]
        public string ConversationId { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = string.Empty;

        [JsonProperty("tenantId")]
        public string? TenantId { get; set; }

        [JsonProperty("userId")]
        public string? UserId { get; set; }

        [JsonProperty("sessionId")]
        public string? SessionId { get; set; }

        [JsonProperty("agentId")]
        public string? AgentId { get; set; }

        [JsonProperty("timestamp")]
        public long Timestamp { get; set; }

        [JsonProperty("sessionState")]
        public string SessionState { get; set; } = string.Empty;
    }
}