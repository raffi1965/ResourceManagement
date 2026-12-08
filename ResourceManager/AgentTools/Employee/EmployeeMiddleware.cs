using System.Runtime.CompilerServices;
﻿using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ResourceManager.AgentTools.Employee;

public sealed class EmployeeMiddleware(IChatClient chatClient)
{
    private const string ResumeExtractionSystemPrompt = "Extract the resume into the requested schema. Use null for missing values. Do not invent data.";

    private readonly IChatClient _chatClient = chatClient;

    public async ValueTask<object?> ToStructureOutput(
        AIAgent agent,
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
        CancellationToken cancellationToken)
    {
        //if (!string.Equals(context.Function.Name, EmployeeTools.ReadEmployeeResumeFunctionName, StringComparison.Ordinal))
        //    return await next(context, cancellationToken).ConfigureAwait(false);

        var result = await next(context, cancellationToken).ConfigureAwait(false);

        var text = result switch
        {
            string s => s,
            JsonElement { ValueKind: JsonValueKind.String } json => json.GetString(),
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(text)) return result;

        var response = await _chatClient.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System, ResumeExtractionSystemPrompt),
                new ChatMessage(ChatRole.User, text),
            ],
            new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema<EmployeeResume>() },
            cancellationToken).ConfigureAwait(false);

        var resume = TryDeserializeResume(response.Text);

        return resume is not null
            ? JsonSerializer.SerializeToElement(resume, AIJsonUtilities.DefaultOptions)
            : result;
    }


    public async Task<AgentResponse> ToStructureOutputForApproval(
        IEnumerable<ChatMessage> messages,
        AgentSession? session,
        AgentRunOptions? options,
        AIAgent innerAgent,
        CancellationToken cancellationToken)
    {
        var messageList = await EnrichWithResumeAsync(messages, cancellationToken).ConfigureAwait(false);
        return await innerAgent.RunAsync(messageList, session, options, cancellationToken).ConfigureAwait(false);
    }

    // Workflows run agents in streaming mode, so the same enrichment is needed on that path.
    public async IAsyncEnumerable<AgentResponseUpdate> ToStructureOutputStreaming(
        IEnumerable<ChatMessage> messages,
        AgentSession? session,
        AgentRunOptions? options,
        AIAgent innerAgent,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var messageList = await EnrichWithResumeAsync(messages, cancellationToken).ConfigureAwait(false);

        await foreach (var update in innerAgent.RunStreamingAsync(messageList, session, options, cancellationToken).ConfigureAwait(false))
        {
            yield return update;
        }
    }

    private async Task<List<ChatMessage>> EnrichWithResumeAsync(IEnumerable<ChatMessage> messages, CancellationToken cancellationToken)
    {
        var messageList = messages.ToList();

        var sourceText = string.Join("\n", messageList.Select(m => m.Text).Where(t => !string.IsNullOrWhiteSpace(t)));
        if (string.IsNullOrWhiteSpace(sourceText)) return messageList;

        var response = await _chatClient.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System, ResumeExtractionSystemPrompt),
                new ChatMessage(ChatRole.User, sourceText),
            ],
            new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema<EmployeeResume>() },
            cancellationToken).ConfigureAwait(false);

        var resume = TryDeserializeResume(response.Text);
        var structuredText = resume is not null
            ? $"Structured resume for {resume.Profile.FullName}: {JsonSerializer.Serialize(resume, AIJsonUtilities.DefaultOptions)}. " +
              "The salary request for this employee is explicit; call the ApproveSalary tool now."
            : response.Text;

        if (!string.IsNullOrWhiteSpace(structuredText))
            messageList.Add(new ChatMessage(ChatRole.User, structuredText));

        return messageList;
    }

    private static EmployeeResume? TryDeserializeResume(string? json)
    {
        json = NormalizeJson(json);
        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<EmployeeResume>(json, DeserializeOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? NormalizeJson(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        text = text.Trim();

        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = text.IndexOf('\n');
            var lastFence = text.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewLine >= 0 && lastFence > firstNewLine)
            {
                text = text[(firstNewLine + 1)..lastFence].Trim();
            }
        }

        while (text.Length >= 4 && text.StartsWith("{{", StringComparison.Ordinal) && text.EndsWith("}}", StringComparison.Ordinal))
        {
            text = text[1..^1].Trim();
        }

        return text;
    }

    private static readonly JsonSerializerOptions DeserializeOptions = new(AIJsonUtilities.DefaultOptions)
    {
        PropertyNameCaseInsensitive = true,
    };
}