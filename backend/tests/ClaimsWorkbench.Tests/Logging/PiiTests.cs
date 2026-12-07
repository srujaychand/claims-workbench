using ClaimsWorkbench.Api.Common.Logging;

namespace ClaimsWorkbench.Tests.Logging;

public class PiiTests
{
    [Theory]
    [InlineData("priya.sharma@protectyou.example", "p***@protectyou.example")]
    [InlineData("a@b.c", "a***@b.c")]
    [InlineData("no-at-sign", "***")]
    [InlineData("@protectyou.example", "***")]
    [InlineData("trailing@", "***")]
    [InlineData("", "(empty)")]
    [InlineData(null, "(empty)")]
    public void MaskEmail_keeps_only_first_letter_and_domain(string? email, string expected) =>
        Assert.Equal(expected, Pii.MaskEmail(email));
}
