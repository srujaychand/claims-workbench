using System.ComponentModel.DataAnnotations;
using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Dtos;

/// <summary>Document metadata (contract §5.4).</summary>
public sealed record DocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    DocumentCategory Category,
    UserRef UploadedBy,
    DateTime UploadedAt);

/// <summary><c>POST /claims/{id}/documents</c> (multipart/form-data).</summary>
public sealed class UploadDocumentForm
{
    // Field guidance is on the Upload action: the OpenAPI generator copies a form property's comment
    // onto the whole request body, which reads wrongly.
    [Required]
    public IFormFile? File { get; init; }

    [Required]
    public DocumentCategory? Category { get; init; }
}

/// <summary>
/// An upload as the service sees it: no HTTP types. <see cref="OpenRead"/> may be called more than once
/// (once to check the file signature, once to store it).
/// </summary>
public sealed record DocumentUpload(
    string FileName,
    string ContentType,
    long Length,
    DocumentCategory Category,
    Func<Stream> OpenRead);

/// <summary>A document's bytes for download.</summary>
public sealed record DocumentContent(Stream Content, string ContentType, string FileName);
