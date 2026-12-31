namespace Crm.Api.Common;

public static class FinancialMath
{
    public static long CalculateInvoiceCents(IEnumerable<(decimal Hours, long RateCents)> lines) =>
        lines.Sum(line => decimal.ToInt64(decimal.Round(line.Hours * line.RateCents, 0, MidpointRounding.AwayFromZero)));

    public static long RemainingCents(long totalCents, IEnumerable<long> payments) =>
        Math.Max(0, totalCents - payments.Sum());
}
