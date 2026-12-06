namespace ClaimsWorkbench.Api.Domain;

public sealed record MarketSettings(string Currency, int SlaDays);

/// <summary>
/// Per-market currency and SLA, loaded from the "Markets" configuration section (CLAUDE.md §5:
/// SLA comes from config). Fails fast at startup if any market is missing.
/// </summary>
public sealed class MarketCatalog
{
    private readonly IReadOnlyDictionary<Market, MarketSettings> _markets;

    public MarketCatalog(IReadOnlyDictionary<Market, MarketSettings> markets)
    {
        var missing = Enum.GetValues<Market>().Where(m => !markets.ContainsKey(m)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Markets configuration is missing: {string.Join(", ", missing)}");
        _markets = markets;
    }

    public MarketSettings this[Market market] => _markets[market];

    public DateTimeOffset SlaDueDate(Market market, DateTimeOffset reportedAt) => reportedAt.AddDays(_markets[market].SlaDays);

    public static MarketCatalog FromConfiguration(IConfiguration configuration) =>
        new(configuration.GetSection("Markets").Get<Dictionary<Market, MarketSettings>>() ?? []);
}
