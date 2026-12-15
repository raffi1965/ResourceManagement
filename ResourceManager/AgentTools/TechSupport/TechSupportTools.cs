using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace ResourceManager.AgentTools.TechSupport;

public sealed class TechSupportTools
{
    public TechSupportTools()
    {
    }

    public IEnumerable<AITool> GetTools()
    {
        yield return AIFunctionFactory.Create(GetTechInfo, nameof(GetTechInfo));
    }

    [Description("Tech support tool that provides technical assistance")]
    public async Task<IReadOnlyList<string>> GetTechInfo(CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(new List<string>
        {
            "I am Tech support tool under maintenance."
        });
    }
}
