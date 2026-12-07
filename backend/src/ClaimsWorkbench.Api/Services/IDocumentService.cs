using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Dtos;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Claim documents: list, upload and download.</summary>
public interface IDocumentService
{
    Task<ServiceResult<IReadOnlyList<DocumentDto>>> GetDocumentsAsync(CurrentUser user, Guid claimId, CancellationToken ct);

    /// <summary>Validates and stores the file, then records its metadata and a <c>DocumentUploaded</c> activity.</summary>
    Task<ServiceResult<DocumentDto>> UploadAsync(CurrentUser user, Guid claimId, DocumentUpload upload, CancellationToken ct);

    /// <summary>The document's bytes; the caller disposes the stream.</summary>
    Task<ServiceResult<DocumentContent>> DownloadAsync(CurrentUser user, Guid claimId, Guid documentId, CancellationToken ct);
}
