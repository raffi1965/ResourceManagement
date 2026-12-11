namespace ResourceManager.Infrastructure;

public static class CosmosDbOptions
{
    public static (string connectionString, string databaseName, string containerName, string key) GetCosmosDbOptions(IConfiguration configuration)
    {
        var cosmosDbConnectionString = configuration["CosmosDB:ConnectionString"] ?? throw new InvalidOperationException("COSMOSDB_CONNECTION_STRING is not configured");
        var cosmosDbDatabaseName = configuration["CosmosDB:DatabaseName"] ?? throw new InvalidOperationException("COSMOSDB_DATABASE_NAME is not configured");
        var cosmosDbContainerName = configuration["CosmosDB:ContainerName"] ?? throw new InvalidOperationException("COSMOSDB_CONTAINER_NAME is not configured");
        var cosmosDbKey = configuration["CosmosDB:Key"] ?? throw new InvalidOperationException("COSMOSDB_KEY is not configured");

        return (cosmosDbConnectionString, cosmosDbDatabaseName, cosmosDbContainerName, cosmosDbKey);
    }

}
