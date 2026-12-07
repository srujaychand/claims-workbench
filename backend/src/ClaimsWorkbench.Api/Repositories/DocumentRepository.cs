using System.Linq.Expressions;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>EF Core implementation of <see cref="IDocumentRepository"/>.</summary>
public sealed class DocumentRepository(ClaimsDbContext db) : IDocumentRepository
{
    private static readonly Expression<Func<ClaimDocument, DocumentRow>> ToRow = d => new DocumentRow(
        d.Id,
        d.FileName,
        d.StoredName,
        d.ContentType,
        d.SizeBytes,
        d.Category,
        d.UploadedById,
        d.UploadedBy.FullName,
        d.UploadedAt);

    public async Task<IReadOnlyList<DocumentRow>> GetForClaimAsync(Guid claimId, CancellationToken ct) =>
        await db.ClaimDocuments.AsNoTracking()
            .Where(d => d.ClaimId == claimId)
            .OrderByDescending(d => d.UploadedAt)
            .ThenByDescending(d => d.Id)
            .Select(ToRow)
            .ToListAsync(ct);

    public Task<DocumentRow?> GetAsync(Guid claimId, Guid documentId, CancellationToken ct) =>
        db.ClaimDocuments.AsNoTracking()
            .Where(d => d.Id == documentId && d.ClaimId == claimId)
            .Select(ToRow)
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(ClaimDocument document, ClaimActivity activity, CancellationToken ct)
    {
        db.ClaimDocuments.Add(document);
        db.ClaimActivities.Add(activity);
        await db.SaveChangesAsync(ct);   // one transaction: metadata + timeline entry
    }
}
