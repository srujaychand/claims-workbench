using System.Linq.Expressions;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>EF Core implementation of <see cref="IMessageRepository"/>.</summary>
public sealed class MessageRepository(ClaimsDbContext db) : IMessageRepository
{
    private static readonly Expression<Func<RepairerMessage, MessageRow>> ToRow = m => new MessageRow(
        m.Id,
        m.RepairerId,
        m.Repairer.Name,
        m.Direction,
        m.Body,
        m.SentById,
        m.SentBy != null ? m.SentBy.FullName : null,
        m.SentAt,
        m.Status,
        m.ReadAt);

    public async Task<IReadOnlyList<MessageRow>> GetForClaimAsync(Guid claimId, CancellationToken ct) =>
        await db.RepairerMessages.AsNoTracking()
            .Where(m => m.ClaimId == claimId)
            .OrderBy(m => m.SentAt)
            .ThenBy(m => m.Id)
            .Select(ToRow)
            .ToListAsync(ct);

    public Task<MessageRow?> GetAsync(Guid messageId, CancellationToken ct) =>
        db.RepairerMessages.AsNoTracking().Where(m => m.Id == messageId).Select(ToRow).FirstOrDefaultAsync(ct);

    public async Task AddAsync(RepairerMessage message, ClaimActivity activity, CancellationToken ct)
    {
        db.RepairerMessages.Add(message);
        db.ClaimActivities.Add(activity);
        await db.SaveChangesAsync(ct);   // one transaction: message + timeline entry
    }

    /// <summary>A single UPDATE on the message rows; the claim row (and its version) is untouched.</summary>
    public Task<int> MarkInboundReadAsync(Guid claimId, DateTime readAt, CancellationToken ct) =>
        db.RepairerMessages
            .Where(m => m.ClaimId == claimId && m.Direction == MessageDirection.Inbound && m.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAt, readAt), ct);
}
