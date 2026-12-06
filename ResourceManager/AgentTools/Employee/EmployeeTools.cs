using System.ComponentModel;
using System.Text;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig;

namespace ResourceManager.AgentTools.Employee;

/// <summary>
/// Agent tools that read employee PDF files (e.g. CVs/resumes) from the 'employee' blob container.
/// </summary>
public class EmployeeTools
{
    public const string ContainerName = "employee";

    private readonly BlobContainerClient _container;
    private readonly IChatClient _chatClient;

    public EmployeeTools(BlobServiceClient blobServiceClient, IChatClient chatClient)
    {
        _container = blobServiceClient.GetBlobContainerClient(ContainerName);
        _chatClient = chatClient;
    }

    public IEnumerable<AITool> GetTools()
    {
        yield return AIFunctionFactory.Create(ListEmployeePdfs);
        yield return AIFunctionFactory.Create(ReadEmployeePdf);
    }

    [Description("Lists the names of all PDF files stored in the 'employee' blob container. File names look like 'Tamsin_Blackwood.pdf'.")]
    public async Task<IReadOnlyList<string>> ListEmployeePdfs(CancellationToken cancellationToken = default)
    {
        var listed = await ListPdfNamesAsync(cancellationToken);
        if (listed.Error is not null)
        {
            return [listed.Error];
        }

        return listed.Names;
    }

    [Description("Reads an employee resume/CV from the 'employee' blob container and returns structured resume data as JSON. Pass the person's name, e.g. 'Tamsin Blackwood'. Do not invent a file name.")]
    public async Task<EmployeeResume?> ReadEmployeePdf(
        [Description("Employee name, e.g. 'Tamsin Blackwood'. An exact blob name such as 'Tamsin_Blackwood.pdf' is also accepted.")] string blobName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(blobName, nameof(blobName));

        var listed = await ListPdfNamesAsync(cancellationToken);

        if (listed.Error is not null) return null;

        if (listed.Names.Count == 0) return null;

        if (!TryResolveBlobName(blobName, listed.Names, out var resolved, out _))
        {
            return null;
        }

        BlobClient blob = _container.GetBlobClient(resolved);

        try
        {
            using var pdfStream = new MemoryStream();
            await blob.DownloadToAsync(pdfStream, cancellationToken);
            pdfStream.Position = 0;

            using PdfDocument document = PdfDocument.Open(pdfStream);

            var text = new StringBuilder();
            text.AppendLine($"File: {resolved}");

            foreach (var page in document.GetPages())
            {
                text.AppendLine($"--- Page {page.Number} ---");
                text.AppendLine(page.Text);
            }

            var response = await _chatClient.GetResponseAsync<EmployeeResume>(
                [
                    new ChatMessage(ChatRole.System,
                        "Extract the resume into the requested schema. Use null for missing values. Do not invent data."),
                    new ChatMessage(ChatRole.User, text.ToString())
                ],
                cancellationToken: cancellationToken);

            return response.TryGetResult(out var resume) ? resume : null;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            throw;
        }
        catch(Exception ex)
        {
            throw new Exception($"Error reading PDF '{blobName}': {ex.Message}", ex);
        }
    }

    private async Task<(List<string> Names, string? Error)> ListPdfNamesAsync(CancellationToken cancellationToken)
    {
        var names = new List<string>();

        try
        {
            await foreach (BlobItem item in _container.GetBlobsAsync(cancellationToken: cancellationToken))
            {
                if (item.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(item.Name);
                }
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return ([], $"Error: container '{ContainerName}' was not found in the storage account.");
        }

        return (names, null);
    }

    /// <summary>
    /// Maps a person name or a guessed file name onto one stored PDF.
    /// Blob names are First_Last.pdf; users ask for "First Last".
    /// </summary>
    private static bool TryResolveBlobName(string query, IReadOnlyList<string> names, out string resolved, out string error)
    {
        var exact = names.FirstOrDefault(n => n.Equals(query.Trim(), StringComparison.Ordinal));
        if (exact is not null)
        {
            resolved = exact;
            error = "";
            return true;
        }

        var caseInsensitive = names.Where(n => n.Equals(query.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (caseInsensitive.Count == 1)
        {
            resolved = caseInsensitive[0];
            error = "";
            return true;
        }

        var queryTokens = NameTokens(query);
        if (queryTokens.Count == 0)
        {
            resolved = "";
            error = "Error: employee name is required.";
            return false;
        }

        var matches = names.Where(name =>
        {
            var fileTokens = NameTokens(Path.GetFileNameWithoutExtension(name));

            return TokensCover(queryTokens, fileTokens);
        }).ToList();

        if (matches.Count == 1)
        {
            resolved = matches[0];
            error = "";
            return true;
        }

        resolved = "";
        if (matches.Count == 0)
        {
            error = $"Error: no employee PDF matched '{query}'. Available files: {string.Join(", ", names)}.";
            return false;
        }

        // Prefer the file whose name is exactly the query, not a longer name that merely contains it.
        var exactTokenMatches = matches.Where(name =>
        {
            var fileTokens = NameTokens(Path.GetFileNameWithoutExtension(name));
            return fileTokens.Count == queryTokens.Count;
        }).ToList();

        if (exactTokenMatches.Count == 1)
        {
            resolved = exactTokenMatches[0];
            error = "";
            return true;
        }

        var shown = exactTokenMatches.Count > 1 ? exactTokenMatches : matches;
        error = $"Error: multiple employee PDFs match '{query}': {string.Join(", ", shown)}.";
        return false;
    }

    private static readonly HashSet<string> NameStopWords = new(StringComparer.Ordinal)
    {
        "a", "cv", "curriculum", "employee", "file", "for", "me", "of", "pdf", "resume", "the", "vitae"
    };

    private static List<string> NameTokens(string value)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        void Flush()
        {
            if (current.Length < 2)
            {
                current.Clear();
                return;
            }

            var token = current.ToString();
            current.Clear();
            if (!NameStopWords.Contains(token)) tokens.Add(token);
        }

        foreach (var c in value)
        {
            if (char.IsLetterOrDigit(c)) current.Append(char.ToLowerInvariant(c));
            else Flush();
        }

        Flush();
        return tokens;
    }

    private static bool TokensCover(List<string> queryTokens, List<string> fileTokens)
    {
        var used = new bool[fileTokens.Count];
        foreach (var queryToken in queryTokens)
        {
            var found = false;
            for (var i = 0; i < fileTokens.Count; i++)
            {
                if (used[i] || fileTokens[i] != queryToken) continue;
                used[i] = true;
                found = true;
                break;
            }

            if (!found) return false;
        }

        return true;
    }
}
