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

    public IEnumerable<AITool> GetTools()
    {
        yield return AIFunctionFactory.Create(GetHrInfo, nameof(GetHrInfo));
    }

    [Description("HR tool that provides HR related information")]
    public async Task<IReadOnlyList<string>> GetHrInfo(CancellationToken cancellationToken = default)
    {
        return await Task.FromResult(new List<string>
        {
            "I am Hr tool under maintenance."
        });
    }
   

}
