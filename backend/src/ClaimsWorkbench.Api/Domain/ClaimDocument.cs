namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// Metadata for an uploaded file. The file is stored under <see cref="StoredName"/> (a generated GUID name);
/// <see cref="FileName"/> is the user's original name, kept as metadata only (CLAUDE.md §8).
/// </summary>
public class ClaimDocument
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public string FileName { get; set; } = "";
    public string StoredName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public DocumentCategory Category { get; set; }
    public Guid UploadedById { get; set; }
    public AppUser UploadedBy { get; set; } = null!;
    public DateTimeOffset UploadedAt { get; set; }
}
