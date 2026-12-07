using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ResourceManager.AgentTools.Employee;

public sealed class EmployeeMiddleware(IChatClient chatClient)
{
    private const string ResumeExtractionSystemPrompt = "Extract the resume into the requested schema. Use null for missing values. Do not invent data.";

    private readonly IChatClient _chatClient = chatClient;

    public async ValueTask<object?> HandleFunctionInvocationAsync(
        AIAgent agent,
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(context.Function.Name, EmployeeTools.ReadEmployeePdfFunctionName, StringComparison.Ordinal))
            return await next(context, cancellationToken).ConfigureAwait(false);

        var result = await next(context, cancellationToken).ConfigureAwait(false);

        var text = result switch
        {
            string s => s,
            JsonElement { ValueKind: JsonValueKind.String } json => json.GetString(),
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(text)) return result;

        var response = await _chatClient.GetResponseAsync<EmployeeResume>(
            [
                new ChatMessage(ChatRole.System, ResumeExtractionSystemPrompt),
                new ChatMessage(ChatRole.User, text),
            ],
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return response.TryGetResult(out var resume)
                        ? JsonSerializer.SerializeToElement(resume, AIJsonUtilities.DefaultOptions)
                        : result;
    }
}