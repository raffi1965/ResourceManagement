
using AGUI.Client;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

var httpClient = new HttpClient();

var aguiIChatClientOptions = new AGUIChatClientOptions(httpClient, "https://localhost:7274/agui/workflow-salary-approve");

var aguiClient = new AGUIChatClient(aguiIChatClientOptions);

var aiAgent = aguiClient.AsAIAgent(new ChatClientAgentOptions
{
    Name = "ConsoleSalaryApprover",
    Description = "You approve salary request for a human",
    UseProvidedChatClientAsIs = true,
});

var session = await aiAgent.CreateSessionAsync();
var threadId = Guid.NewGuid().ToString("N");

Console.WriteLine("Enter a message to send to the agent:");

var userInput = Console.ReadLine();

if (string.IsNullOrWhiteSpace(userInput))    return;

await StreamTurnAsync(aiAgent, session, threadId, [new ChatMessage(ChatRole.User, userInput)]);

Console.WriteLine("\nDone. Press Enter to exit.");
Console.ReadLine();

static async Task StreamTurnAsync(AIAgent agent, AgentSession session, string threadId, IEnumerable<ChatMessage> messages)
{
    var pendingApprovals = new List<ToolApprovalRequestContent>();
    var seenApprovalRequestIds = new HashSet<string>(StringComparer.Ordinal);
    var runOptions = new ChatClientAgentRunOptions(new ChatOptions { ConversationId = threadId });

    await foreach (var response in agent.RunStreamingAsync(messages, session, runOptions))
    {
        if (!string.IsNullOrEmpty(response.Text))
            Console.Write(response.Text);

        foreach (var content in response.Contents)
        {
            if (content is ErrorContent error)
                Console.Error.WriteLine($"\n[AG-UI Error] {error.ErrorCode}: {error.Message}");
            //else if (content is FunctionResultContent functionResult && functionResult.Result is not null)
            //    Console.WriteLine($"\n[Tool Result] {functionResult.Result}");
            else if (content is ToolApprovalRequestContent approvalRequest && seenApprovalRequestIds.Add(approvalRequest.RequestId))
                pendingApprovals.Add(approvalRequest);
        }
    }

    if (pendingApprovals.Count == 0) return;

    var approvalResponses = new List<AIContent>();

    foreach (var request in pendingApprovals)
    {
        var toolName = (request.ToolCall as FunctionCallContent)?.Name ?? request.ToolCall.CallId;
        
        Console.Write($"\nApprove tool call '{toolName}'? (y/n): ");
        
        var answer = Console.ReadLine();
        var approved = string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase);

        Console.WriteLine(approved ? $"Approved '{toolName}'. Sending response..." : $"Rejected '{toolName}'. Sending response...");

        approvalResponses.Add(request.CreateResponse(approved));
    }

    await StreamTurnAsync(agent, session, threadId, [new ChatMessage(ChatRole.User, approvalResponses)]);
}