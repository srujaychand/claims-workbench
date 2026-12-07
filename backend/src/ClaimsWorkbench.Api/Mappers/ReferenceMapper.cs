using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Mappers;

public static class ReferenceMapper
{
    public static RepairerDto ToDto(Repairer r) => new(r.Id, r.Name, r.Market, r.Email, r.Phone);

    public static AdjusterDto ToDto(AdjusterRow a) => new(a.Id, a.FullName, a.Email, a.Markets, a.OpenClaimCount);
}
