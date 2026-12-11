using Microsoft.Agents.AI;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.Models;


namespace ResourceManager.Endpoints;


public sealed record CharRequest(string message, string? conversationId);

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/agents");

        app.MapPost("/chat", async Task<IResult> (CharRequest request, IServiceProvider serviceProvider) =>
        {
            if(string.IsNullOrEmpty(request.message))
            {
                return Results.BadRequest("Message is required.");
            }
            var agentsEnum = new AgentsEnum();
            var employeeAgent = serviceProvider.GetRequiredKeyedService<AIAgent>(agentsEnum.EmployeeAgent);

            var response = await employeeAgent.RunAsync<EmployeeResume>(request.message);

            return Results.Ok(response.Result);
        });
        return app;
    }
}
