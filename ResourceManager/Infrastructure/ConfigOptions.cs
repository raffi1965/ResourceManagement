namespace ResourceManager.Infrastructure;

public static class ConfigOptions
{
    public static (string, Uri, string, string, string) GetAzureAIOptions(IConfiguration configuration)
    {
        var azureOpernAiKey = configuration["AZURE_OPEN_AI_KEY"] ?? throw new InvalidOperationException("AZURE_OPEN_AI_KEY is not configured");
        var azureOpenAiEndpoint = configuration["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException("AZURE_ENDPOINT is not configured.");
        var deployedModel = configuration["AzureOpenAI:DeploymentModel"] ?? throw new InvalidOperationException("AZURE_DEPLOYMENT_MODEL is not configured.");
        var embeddingModel = configuration["AzureOpenAI:EmbeddingModel"] ?? throw new InvalidProgramException("EMBEDDING_MODEL is not configured");
        var tenantId = configuration["AzureOpenAI:TenantId"] ?? throw new InvalidProgramException("TENANT_ID is not configured");


        var uri = AzureOpenAIEndpoint(azureOpenAiEndpoint);

        return (azureOpernAiKey, uri, deployedModel, embeddingModel, tenantId);      
    }

    /// <summary>
    /// The OpenAI SDK calls {endpoint}/chat/completions. Azure OpenAI serves that API at /openai/v1/,
    /// while the portal shows the resource root. A root endpoint returns HTTP 404 and the agent never reaches its tools.
    /// </summary>
    private static Uri AzureOpenAIEndpoint(string endpoint)
    {
        var trimmed = endpoint.TrimEnd('/');
        if (!trimmed.Contains("/openai/", StringComparison.OrdinalIgnoreCase))
            trimmed += "/openai/v1";

        return new Uri(trimmed + "/");
    }
}
