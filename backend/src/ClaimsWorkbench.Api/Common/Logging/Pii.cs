namespace ClaimsWorkbench.Api.Common.Logging;

/// <summary>
/// Masking for the rare case where a personal value must appear in a log (CLAUDE.md §8a), e.g. a failed
/// login. The primary rule is still: log IDs, not people.
/// </summary>
public static class Pii
{
    /// <summary><c>priya.sharma@protectyou.example</c> → <c>p***@protectyou.example</c>.</summary>
    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "(empty)";
        var at = email.IndexOf('@');
        if (at <= 0 || at == email.Length - 1) return "***";
        return $"{email[0]}***{email[at..]}";
    }
}
