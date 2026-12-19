using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using ResourceManager.AgentTools;
using ResourceManager.AgentTools.Employee.Models;


namespace ResourceManager.Endpoints;


public sealed record CharRequest(string message, string? conversationId);

public static class EmployeeChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/agents");

        app.MapPost("/employee-resume", async Task<IResult> (CharRequest request, IServiceProvider serviceProvider) =>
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

        app.MapPost("/approve-salary-hitl", async Task<IResult> (CharRequest request, IServiceProvider serviceProvider) =>
        {
            if (string.IsNullOrEmpty(request.message))
            {
                return Results.BadRequest("Message is required.");
            }
            var agentsEnum = new AgentsEnum();
            var salaryApproverAgent = serviceProvider.GetRequiredKeyedService<AIAgent>(agentsEnum.SalaryApproverAgent);

            var response = await salaryApproverAgent.RunAsync(request.message);

            return Results.Ok(response);
        });

        app.MapAGUIServer("/agui/workflow-salary-approve", (httpContext) =>
        {
            var agentsEnum = new AgentsEnum();
            var agent = httpContext.RequestServices.GetRequiredKeyedService<AIAgent>(agentsEnum.Workflow_SalaryApproval);

            return agent;
        });

        app.MapAGUIServer("/agui/workflow-root-dispatcher", (httpContext) =>
        {
            var agentsEnum = new AgentsEnum();
            var agent = httpContext.RequestServices.GetRequiredKeyedService<AIAgent>(agentsEnum.RootDispatcherAgent);

            return agent;
        });

        return app;
    }
}
