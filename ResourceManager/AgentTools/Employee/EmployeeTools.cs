using System.ComponentModel;
using System.Diagnostics;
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

    public const string ReadEmployeeResumeFunctionName = nameof(ReadEmployeeResume);

    public EmployeeTools(BlobServiceClient blobServiceClient)
    {
        _container = blobServiceClient.GetBlobContainerClient(ContainerName);
    }

    public IEnumerable<AITool> GetTools()
    {
        yield return AIFunctionFactory.Create(ListEmployeePdfs, nameof(ListEmployeePdfs));
        yield return AIFunctionFactory.Create(ReadEmployeeResume, nameof(ReadEmployeeResume));
        yield return AIFunctionFactory.Create(ApproveSalary, nameof(ApproveSalary));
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
    public async Task<string?> ReadEmployeeResume(
        [Description("Employee first name, from 'Tamsin Blackwood' will be Tamsin")] string firstName,
        [Description("Employee last name, from 'Tamsin Blackwood' will be Blackwood")] string lastname,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(firstName, nameof(firstName));
        ArgumentNullException.ThrowIfNullOrEmpty(lastname, nameof(lastname));

        var listed = await ListPdfNamesAsync(cancellationToken);

        if (listed.Error is not null) return null;

        if (listed.Names.Count == 0) return null;

        var blobName = $"{firstName}_{lastname}.pdf";

        BlobClient blob = _container.GetBlobClient(blobName);

        try
        {
            using var pdfStream = new MemoryStream();

            await blob.DownloadToAsync(pdfStream, cancellationToken);
            
            pdfStream.Position = 0;

            using PdfDocument document = PdfDocument.Open(pdfStream);

            var text = new StringBuilder();

            text.AppendLine($"File: {blobName}");

            foreach (var page in document.GetPages())
            {
                text.AppendLine($"--- Page {page.Number} ---");
                text.AppendLine(page.Text);
            }

            return text.ToString();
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

    //[Description("Approve a salary request for an employee")]
    //public Task<string> ApproveSalary(EmployeeResume employeeResume)
    //{
    //    Trace.WriteLine("Salary request approved for employee: " + employeeResume.Profile.FullName);
    //    return Task.FromResult("Salary request approved.");
    //}

    [Description("Approve a salary request for an employee")]
    public Task<string> ApproveSalary(string firstName, string lastName)
    {
        Trace.WriteLine("Salary request approved for employee: " + firstName + " " + lastName);
        return Task.FromResult("Salary request approved.");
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
}
