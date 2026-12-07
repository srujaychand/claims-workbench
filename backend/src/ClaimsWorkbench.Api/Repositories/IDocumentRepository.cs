using ClaimsWorkbench.Api.Domain;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>Data access for document metadata. The bytes live in <c>IFileStorage</c>.</summary>
public interface IDocumentRepository
{
    /// <summary>A claim's documents, newest first.</summary>
    Task<IReadOnlyList<DocumentRow>> GetForClaimAsync(Guid claimId, CancellationToken ct);

    /// <summary>The document if it exists <b>on this claim</b>; otherwise null.</summary>
    Task<DocumentRow?> GetAsync(Guid claimId, Guid documentId, CancellationToken ct);

    /// <summary>Inserts the document and its activity in one transaction.</summary>
    Task AddAsync(ClaimDocument document, ClaimActivity activity, CancellationToken ct);
}
