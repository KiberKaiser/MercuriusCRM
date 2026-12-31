using Crm.Api.Common;
using Xunit;

namespace Crm.Tests;

public sealed class FinancialMathTests
{
    [Fact]
    public void CalculateInvoiceCentsRoundsEachLineOnceAwayFromZero()
    {
        var amount = FinancialMath.CalculateInvoiceCents([(1.5m, 101L), (2m, 199L)]);

        Assert.Equal(550L, amount);
    }

    [Fact]
    public void RemainingCentsNeverFallsBelowZero()
    {
        var remaining = FinancialMath.RemainingCents(1_000, [400, 700]);

        Assert.Equal(0L, remaining);
    }
}
