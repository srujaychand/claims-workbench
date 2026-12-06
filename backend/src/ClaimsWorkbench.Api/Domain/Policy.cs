namespace ClaimsWorkbench.Api.Domain;

/// <summary>
/// A policy snapshot, owned by the policy administration system and read through IPolicyService.
/// Money amounts are in <see cref="Currency"/> (the market's currency).
/// </summary>
public class Policy
{
    public Guid Id { get; set; }
    public string PolicyNumber { get; set; } = "";
    public string HolderName { get; set; } = "";
    public string Product { get; set; } = "";
    public Market Market { get; set; }
    public LossType LossType { get; set; }
    public DateOnly InceptionDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string Currency { get; set; } = "";
    public decimal ExcessAmount { get; set; }
    public decimal CoverageLimitAmount { get; set; }

    public bool Covers(DateOnly lossDate) => InceptionDate <= lossDate && lossDate <= ExpiryDate;
}
