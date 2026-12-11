namespace ResourceManager.Infrastructure;

public static class AzureAiOptions
{
    public static (string, Uri, string, string, string) GetAzureAIOptions(IConfiguration configuration)
    {
        var azureOpernAiKey = configuration["AZURE_OPEN_AI_KEY"] ?? throw new InvalidOperationException("AZURE_OPEN_AI_KEY is not configured");
        var azureOpenAiEndpoint = configuration["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException("AZURE_ENDPOINT is not configured.");
        var deployedModel = configuration["AzureOpenAI:DeploymentModel"] ?? throw new InvalidOperationException("AZURE_DEPLOYMENT_MODEL is not configured.");
        var embeddingModel = configuration["AzureOpenAI:EmbeddingModel"] ?? throw new InvalidProgramException("EMBEDDING_MODEL is not configured");
        var tenantId = configuration["AzureOpenAI:TenantId"] ?? throw new InvalidProgramException("TENANT_ID is not configured");

        return (azureOpernAiKey, new Uri(azureOpenAiEndpoint), deployedModel, embeddingModel, tenantId);
    }

    
}
