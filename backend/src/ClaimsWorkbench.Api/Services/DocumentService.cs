using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Document rules (CLAUDE.md §8): max 10 MB; PDF, JPEG or PNG only; the extension, the declared content
/// type and the file's signature must all agree; stored under a generated name. Uploading never touches
/// the claim row, so it needs no If-Match and can't cause a version conflict.
/// </summary>
public sealed partial class DocumentService(
    IClaimRepository claims,
    IDocumentRepository documents,
    IFileStorage storage,
    TimeProvider clock,
    ILogger<DocumentService> logger) : IDocumentService
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;
    private const int MaxFileNameLength = 255;

    private sealed record AllowedType(string ContentType, string[] Extensions, byte[] Signature);

    private static readonly AllowedType[] AllowedTypes =
    [
        new("application/pdf", [".pdf"], "%PDF-"u8.ToArray()),
        new("image/jpeg", [".jpg", ".jpeg"], [0xFF, 0xD8, 0xFF]),
        new("image/png", [".png"], [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
    ];

    public async Task<ServiceResult<IReadOnlyList<DocumentDto>>> GetDocumentsAsync(CurrentUser user, Guid claimId, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        var rows = await documents.GetForClaimAsync(claimId, ct);
        return rows.Select(DocumentMapper.ToDto).ToList();
    }

    public async Task<ServiceResult<DocumentDto>> UploadAsync(CurrentUser user, Guid claimId, DocumentUpload upload, CancellationToken ct)
    {
        var loaded = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!loaded.IsSuccess) return loaded.Error!;
        var claim = loaded.Value!;

        if (claim.Status == ClaimStatus.Closed) return ClaimErrors.Closed(claim.ClaimNumber);

        var fileName = CleanFileName(upload.FileName);
        var type = await ValidateFileAsync(upload, fileName, ct);
        if (!type.IsSuccess) return type.Error!;

        var now = clock.GetUtcNow().UtcDateTime;
        var document = new ClaimDocument
        {
            Id = Guid.CreateVersion7(now),
            ClaimId = claimId,
            FileName = fileName,
            StoredName = Guid.NewGuid().ToString("N"),   // never the user's name (prevents path traversal)
            ContentType = type.Value!.ContentType,
            SizeBytes = upload.Length,
            Category = upload.Category,
            UploadedById = user.Id,
            UploadedAt = now,
        };

        await using (var content = upload.OpenRead())
        {
            await storage.SaveAsync(document.StoredName, content, ct);
        }

        try
        {
            await documents.AddAsync(document, ActivityFactory.DocumentUploaded(claimId, user.Id, now, document), ct);
        }
        catch
        {
            storage.Delete(document.StoredName);   // no metadata → don't leave an orphaned file
            throw;
        }

        // IDs, type and size only: never the original file name (CLAUDE.md §8a).
        LogDocumentUploaded(logger, document.Id, claimId, document.ContentType, document.SizeBytes);
        var row = await documents.GetAsync(claimId, document.Id, ct)
            ?? throw new InvalidOperationException($"Document {document.Id} disappeared after insert.");
        return DocumentMapper.ToDto(row);
    }

    public async Task<ServiceResult<DocumentContent>> DownloadAsync(CurrentUser user, Guid claimId, Guid documentId, CancellationToken ct)
    {
        var claim = await claims.LoadAccessibleAsync(user, claimId, ct);
        if (!claim.IsSuccess) return claim.Error!;

        var document = await documents.GetAsync(claimId, documentId, ct);
        if (document is null)
            return new ServiceError(ErrorKind.NotFound, "Document not found", $"No document {documentId} exists on this claim.");

        var content = storage.OpenRead(document.StoredName)
            ?? throw new InvalidOperationException($"File for document {documentId} is missing from storage.");
        return new DocumentContent(content, document.ContentType, document.FileName);
    }

    /// <summary>Size, allow-listed content type, matching extension and matching file signature.</summary>
    private static async Task<ServiceResult<AllowedType>> ValidateFileAsync(DocumentUpload upload, string fileName, CancellationToken ct)
    {
        const string field = "file";
        if (upload.Length == 0) return ServiceErrors.Validation(field, "The file is empty.");
        if (upload.Length > MaxSizeBytes) return ServiceErrors.Validation(field, "The file is larger than 10 MB.");

        var contentType = upload.ContentType.Split(';')[0].Trim().ToLowerInvariant();
        var type = AllowedTypes.FirstOrDefault(t => t.ContentType == contentType);
        if (type is null)
            return ServiceErrors.Validation(field, "Only PDF, JPEG and PNG files are allowed.");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!type.Extensions.Contains(extension))
            return ServiceErrors.Validation(field, $"The file extension does not match its type ({contentType}).");

        var header = new byte[type.Signature.Length];
        await using (var stream = upload.OpenRead())
        {
            var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
            if (read < header.Length || !header.AsSpan().SequenceEqual(type.Signature))
                return ServiceErrors.Validation(field, $"The file content is not a valid {type.Extensions[0].TrimStart('.').ToUpperInvariant()} file.");
        }
        return type;
    }

    /// <summary>The user's file name as display metadata only: no path, no control characters, bounded length.</summary>
    private static string CleanFileName(string raw)
    {
        var name = Path.GetFileName(raw.Replace('\\', '/'));
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (name.Length > MaxFileNameLength)
        {
            var extension = Path.GetExtension(name);
            name = name[..(MaxFileNameLength - extension.Length)] + extension;
        }
        return name.Length == 0 ? "document" : name;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Document {DocumentId} uploaded to claim {ClaimId} ({ContentType}, {SizeBytes} bytes)")]
    private static partial void LogDocumentUploaded(ILogger logger, Guid documentId, Guid claimId, string contentType, long sizeBytes);
}
