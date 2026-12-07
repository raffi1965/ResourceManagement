using Azure.Storage.Blobs;
using ResourceManager.AgentTools.Employee;

namespace ResourceManager.Infrastructure;

public static class ToolsRegistrationExtension
{
    public static void RegisterTools(WebApplicationBuilder builder, IServiceCollection services, IConfiguration configuration)
    {
        // Set via user secrets or the AzureStorage__ConnectionString environment variable (never in appsettings*.json).
        var connectionString = configuration["AzureStorageConnectionString"] ?? throw new InvalidOperationException("AzureStorageConnectionString is not configured.");

        builder.Services.AddSingleton(_ => new BlobServiceClient(connectionString));
        builder.Services.AddSingleton<EmployeeTools>();
        builder.Services.AddSingleton<EmployeeMiddleware>();
    }
}
