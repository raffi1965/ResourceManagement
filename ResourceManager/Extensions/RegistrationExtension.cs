using Azure.Storage.Blobs;
using ResourceManager.AgentTools.Employee;
using ResourceManager.AgentTools.Employee.HistoryProviders;
using ResourceManager.AgentTools.HR;
using ResourceManager.AgentTools.TechSupport;
using ResourceManager.Infrastructure;

namespace ResourceManager.Extensions;

public static class RegistrationExtension
{
    public static void RegisterTools(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        // Set via user secrets or the AzureStorage__ConnectionString environment variable (never in appsettings*.json).
        var connectionString = configuration["AzureStorageConnectionString"] ?? throw new InvalidOperationException("AzureStorageConnectionString is not configured.");
        var (cosmosDbConnectionString, cosmosDbDatabaseName, salaryApprovalChatHistoryContainerName, salaryApprovalAgentSessionContainerName, _) = CosmosDbOptions.GetCosmosDbOptions(configuration);
        var tenantId = configuration["AzureOpenAI:TenantId"] ?? throw new InvalidOperationException("TenantId is not configured.");

        builder.Services.AddHttpClient().AddLogging();

        builder.Services.AddSingleton(_ => new BlobServiceClient(connectionString));
        builder.Services.AddSingleton<EmployeeTools>();
        builder.Services.AddSingleton<TechSupportTools>();
        builder.Services.AddSingleton<HrTools>();

        builder.Services.AddSingleton<EmployeeMiddleware>();

        services.AddSingleton(_ => new SalaryApprovalChatHistoryProvider(cosmosDbConnectionString, cosmosDbDatabaseName, salaryApprovalChatHistoryContainerName, tenantId));
        services.AddSingleton(_ => new CosmosAgentSessionStore(cosmosDbConnectionString, cosmosDbDatabaseName, salaryApprovalAgentSessionContainerName, tenantId));
    }
}
