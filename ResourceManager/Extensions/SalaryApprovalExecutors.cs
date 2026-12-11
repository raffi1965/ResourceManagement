using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using ResourceManager.AgentTools.Employee;

namespace ResourceManager.Extensions;

/// <summary>Asks the human to review a salary-raise request (rendered by DevUI as a form).</summary>
public sealed record SalaryApprovalRequest(string Summary);

/// <summary>The human's decision on a salary-raise request.</summary>
public sealed record SalaryApprovalDecision(string EmployeeFullName, bool Approved);

/// <summary>
/// Turns the upstream agents' conversation into a <see cref="SalaryApprovalRequest"/> that is sent to a RequestPort.
/// DevUI's workflow view only renders RequestPort requests (response.request_info.requested), not tool approvals.
/// </summary>
internal sealed class SalaryApprovalGateExecutor()
    : Executor<List<ChatMessage>, SalaryApprovalRequest>("SalaryApprovalGate")
{
    public override ValueTask<SalaryApprovalRequest> HandleAsync(
        List<ChatMessage> message, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var last = message.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text));
        return ValueTask.FromResult(new SalaryApprovalRequest(last?.Text ?? "Review the salary request."));
    }
}

/// <summary>Applies the human's decision: approves the salary only when explicitly approved.</summary>
internal sealed class SalaryDecisionExecutor(EmployeeTools employeeTools)
    : Executor<SalaryApprovalDecision>("SalaryDecision")
{
    public override async ValueTask HandleAsync(
        SalaryApprovalDecision message, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        var result = message.Approved
            ? await employeeTools.ApproveSalary(message.EmployeeFullName)
            : $"Salary request for {message.EmployeeFullName} was rejected.";

        await context.YieldOutputAsync(result, cancellationToken);
    }
}
