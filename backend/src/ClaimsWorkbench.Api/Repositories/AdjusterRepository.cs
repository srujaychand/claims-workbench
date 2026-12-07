using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Repositories;

/// <summary>EF Core implementation of <see cref="IAdjusterRepository"/> over the Identity tables.</summary>
public sealed class AdjusterRepository(ClaimsDbContext db) : IAdjusterRepository
{
    public Task<AppUser?> GetAdjusterAsync(Guid userId, CancellationToken ct) =>
        (from user in db.Users.AsNoTracking()
         join userRole in db.UserRoles on user.Id equals userRole.UserId
         join role in db.Roles on userRole.RoleId equals role.Id
         where user.Id == userId && role.Name == Roles.Adjuster
         select user).FirstOrDefaultAsync(ct);

    public Task<UserRef?> GetUserRefAsync(Guid userId, CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserRef(u.Id, u.FullName))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AdjusterRow>> GetAdjustersAsync(CancellationToken ct) =>
        await (from user in db.Users.AsNoTracking()
               join userRole in db.UserRoles on user.Id equals userRole.UserId
               join role in db.Roles on userRole.RoleId equals role.Id
               where role.Name == Roles.Adjuster
               orderby user.FullName
               select new AdjusterRow(
                   user.Id,
                   user.FullName,
                   user.Email ?? "",
                   user.Markets,
                   db.Claims.Count(c => c.AssignedAdjusterId == user.Id && c.Status != ClaimStatus.Closed)))
            .ToListAsync(ct);
}
