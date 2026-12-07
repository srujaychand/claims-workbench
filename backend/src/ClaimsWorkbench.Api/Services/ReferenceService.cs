using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Results;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Mappers;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Services;

/// <summary>Reference data. The adjuster list is supervisor-only (contract §2).</summary>
public sealed class ReferenceService(IRepairerRepository repairers, IAdjusterRepository adjusters) : IReferenceService
{
    public async Task<ServiceResult<IReadOnlyList<RepairerDto>>> GetRepairersAsync(Market? market, CancellationToken ct)
    {
        var rows = await repairers.GetAllAsync(market, ct);
        return rows.Select(ReferenceMapper.ToDto).ToList();
    }

    public async Task<ServiceResult<IReadOnlyList<AdjusterDto>>> GetAdjustersAsync(CurrentUser user, CancellationToken ct)
    {
        // Role is enforced on the endpoint too; checked here so the rule holds for any caller of the service.
        if (!user.IsSupervisor)
            return new ServiceError(ErrorKind.Forbidden, "Only supervisors can list adjusters");

        var rows = await adjusters.GetAdjustersAsync(ct);
        return rows.Select(ReferenceMapper.ToDto).ToList();
    }
}
