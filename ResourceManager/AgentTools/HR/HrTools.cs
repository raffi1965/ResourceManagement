using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Azure;
using Azure.Storage.Blobs;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig;

namespace ResourceManager.AgentTools.HR;

public sealed class HrTools
{

    public HrTools()
    {
    }

    private static readonly IReadOnlyDictionary<string, int> DepartmentHeadcount =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Engineering"] = 42,
            ["HR"] = 6,
            ["Finance"] = 11,
            ["Sales"] = 25,
            ["Marketing"] = 14,
            ["Operations"] = 18,
            ["IT"] = 9,
        };

    public IEnumerable<AITool> GetTools()
    {
        yield return AIFunctionFactory.Create(GetDepartmentHeadcount, nameof(GetDepartmentHeadcount));
        yield return AIFunctionFactory.Create(ListDepartments, nameof(ListDepartments));
    }

    [Description("Lists all departments with their current employee headcount.")]
    public Task<IReadOnlyList<string>> ListDepartments(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(
            [.. DepartmentHeadcount.Select(d => $"{d.Key}: {d.Value} employees")]);

    [Description("Returns the number of employees in a department. Pass the department name, e.g. 'Engineering'. Returns the list of known departments if the name is not recognized.")]
    public Task<string> GetDepartmentHeadcount(
        [Description("Department name, e.g. 'Engineering'")] string department,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(department) && DepartmentHeadcount.TryGetValue(department.Trim(), out var count))
        {
            return Task.FromResult($"{department.Trim()} has {count} employees.");
        }

        return Task.FromResult(
            $"Unknown department '{department}'. Known departments: {string.Join(", ", DepartmentHeadcount.Keys)}.");
    }
}
