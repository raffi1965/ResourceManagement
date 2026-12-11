using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ResourceManager.AgentTools.Employee.Models;

namespace ResourceManager.AgentTools.Employee;

public sealed class EmployeeMiddleware()
{
    public async Task<AgentResponse> ToStructureOutputForApproval(
        IEnumerable<ChatMessage> messages,
        AgentSession? session,
        AgentRunOptions? options,
        AIAgent innerAgent,
        CancellationToken cancellationToken)
    {
        var response = await innerAgent.RunAsync<EmployeeResume>(session, DeserializeOptions, options, cancellationToken).ConfigureAwait(false);

        return response;    
    }

    private static readonly JsonSerializerOptions DeserializeOptions = new(AIJsonUtilities.DefaultOptions)
    {
        PropertyNameCaseInsensitive = true,
    };
}