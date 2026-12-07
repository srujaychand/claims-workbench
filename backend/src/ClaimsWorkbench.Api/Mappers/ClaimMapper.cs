using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Dtos;
using ClaimsWorkbench.Api.Repositories;

namespace ClaimsWorkbench.Api.Mappers;

/// <summary>Maps claims to API DTOs. EF entities never leave the API (CLAUDE.md §4).</summary>
public static class ClaimMapper
{
    public static ClaimListItemDto ToListItem(ClaimListRow row, DateTime now) => Populate(new ClaimListItemDto(), row, now);

    public static ClaimDetailDto ToDetail(ClaimDetailData data, Policy policy, IReadOnlyList<ClaimStatus> allowedTransitions, DateTime now)
    {
        var c = data.Claim;
        var dto = Populate(new ClaimDetailDto(), ToRow(data), now);

        dto.LossDate = c.LossDate;
        dto.LossLocation = c.LossLocation;
        dto.LossDescription = c.LossDescription;
        dto.ClaimantType = c.ClaimantType;
        dto.ClaimantEmail = c.ClaimantEmail;
        dto.ClaimantPhone = c.ClaimantPhone;
        dto.VehicleRegistration = c.VehicleRegistration;
        dto.PropertyAddress = c.PropertyAddress;
        dto.ClosedAt = c.ClosedAt;
        dto.Policy = new PolicySnapshotDto(
            policy.Id,
            policy.PolicyNumber,
            policy.HolderName,
            policy.Product,
            policy.InceptionDate,
            policy.ExpiryDate,
            new MoneyDto(policy.ExcessAmount, policy.Currency),
            new MoneyDto(policy.CoverageLimitAmount, policy.Currency),
            policy.Covers(c.LossDate));
        dto.AllowedTransitions = allowedTransitions;
        dto.Version = c.Version;
        return dto;
    }

    private static ClaimListRow ToRow(ClaimDetailData data)
    {
        var c = data.Claim;
        return new ClaimListRow(
            c.Id, c.ClaimNumber, c.ClaimantName, c.LossType, c.Market, c.Status, c.Priority,
            c.AssignedAdjusterId, c.AssignedAdjuster?.FullName,
            c.ReportedAt, c.SlaDueDate, c.ClosedAt, c.Currency, c.EstimatedAmount, c.ApprovedAmount,
            data.UnreadMessageCount, data.LastActivityAt);
    }

    private static T Populate<T>(T dto, ClaimListRow r, DateTime now) where T : ClaimListItemDto
    {
        dto.Id = r.Id;
        dto.ClaimNumber = r.ClaimNumber;
        dto.ClaimantName = r.ClaimantName;
        dto.LossType = r.LossType;
        dto.Market = r.Market;
        dto.Status = r.Status;
        dto.Priority = r.Priority;
        dto.AssignedAdjuster = r.AssignedAdjusterId is { } id ? new UserRef(id, r.AssignedAdjusterName ?? "") : null;
        dto.ReportedAt = r.ReportedAt;
        dto.SlaDueDate = r.SlaDueDate;
        dto.IsSlaOverdue = ClaimRules.IsSlaOverdue(r.Status, r.SlaDueDate, now);
        dto.DaysOpen = ClaimRules.DaysOpen(r.ReportedAt, r.ClosedAt, now);
        dto.EstimatedAmount = new MoneyDto(r.EstimatedAmount, r.Currency);
        dto.ApprovedAmount = r.ApprovedAmount is { } approved ? new MoneyDto(approved, r.Currency) : null;
        dto.UnreadMessageCount = r.UnreadMessageCount;
        dto.LastActivityAt = r.LastActivityAt;
        return dto;
    }
}
