namespace ResourceManager.Infrastructure;

public static class CosmosDbOptions
{
    public static (string connectionString, string databaseName, string salaryApprovalChatHistoryContainerName, string salaryApprovalAgentSessionContainerName, string key) GetCosmosDbOptions(IConfiguration configuration)
    {
        var cosmosDbConnectionString = configuration["CosmosDB:ConnectionString"] ?? throw new InvalidOperationException("COSMOSDB_CONNECTION_STRING is not configured");
        var cosmosDbDatabaseName = configuration["CosmosDB:DatabaseName"] ?? throw new InvalidOperationException("COSMOSDB_DATABASE_NAME is not configured");
        var salaryApprovalChatHistoryContainerName = configuration["CosmosDB:SalaryApprovalChatHistoryContainerName"] ?? throw new InvalidOperationException("COSMOSDB_SALARY_APPROVAL_CHAT_HISTORY_CONTAINER_NAME is not configured");
        var salaryApprovalAgentSessionContainerName = configuration["CosmosDB:SalaryApprovalAgentSessionContainerName"] ?? throw new InvalidOperationException("COSMOSDB_SALARY_APPROVAL_AGENT_SESSION_CONTAINER_NAME is not configured");
        var cosmosDbKey = configuration["CosmosDB:Key"] ?? throw new InvalidOperationException("COSMOSDB_KEY is not configured");

        return (cosmosDbConnectionString, cosmosDbDatabaseName, salaryApprovalChatHistoryContainerName, salaryApprovalAgentSessionContainerName, cosmosDbKey);
    }

}
