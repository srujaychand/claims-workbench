using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

/// <summary>Claim documents. Pass-through to <see cref="IDocumentService"/>.</summary>
[Route("api/v1/claims/{id:guid}/documents")]
[TypeFilter<ClaimLogScopeFilter>]
public sealed class DocumentsController(IDocumentService documents) : ApiControllerBase
{
    /// <summary>
    /// Hard cap on the request body: the 10 MB file limit plus room for the multipart envelope. Files up to
    /// this size get a clear 400 from the service; anything larger is refused by form binding before it is
    /// buffered, also as a 400 ValidationProblemDetails ("Request body too large").
    /// </summary>
    private const long MaxRequestBytes = DocumentService.MaxSizeBytes + 1024 * 1024;

    /// <summary>The claim's documents, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DocumentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocuments(Guid id, CancellationToken ct) =>
        ToActionResult(await documents.GetDocumentsAsync(HttpContext.GetCurrentUser(), id, ct), Ok);

    /// <summary>Upload a document (multipart/form-data: <c>file</c>, <c>category</c>). No If-Match.</summary>
    /// <remarks><c>file</c>: a PDF, JPEG or PNG up to 10 MB; the extension must match the file type. <c>category</c>: pick from the list.</remarks>
    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Upload(Guid id, [FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        var file = form.File!;
        var upload = new DocumentUpload(file.FileName, file.ContentType ?? "", file.Length, form.Category!.Value, file.OpenReadStream);
        return ToActionResult(await documents.UploadAsync(HttpContext.GetCurrentUser(), id, upload, ct),
            document => CreatedAtAction(nameof(Download), new { id, documentId = document.Id }, document));
    }

    /// <summary>Download the file as an attachment.</summary>
    [HttpGet("{documentId:guid}/content")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, Guid documentId, CancellationToken ct) =>
        ToActionResult(await documents.DownloadAsync(HttpContext.GetCurrentUser(), id, documentId, ct), content =>
        {
            // The browser must not sniff and render the file as something else.
            Response.Headers.XContentTypeOptions = "nosniff";
            // Passing a download name makes this "Content-Disposition: attachment; filename=…; filename*=…".
            return File(content.Content, content.ContentType, content.FileName);
        });
}
