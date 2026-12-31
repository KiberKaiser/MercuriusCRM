namespace Crm.Api.Features.Expenses;

public static class ExpenseCategories
{
    public static readonly string[] All = ["Software", "Equipment", "Travel", "Fees", "Taxes", "Other"];
}

/// <summary>Fields required to record a workspace expense.</summary>
public sealed record CreateExpenseRequest
{
    /// <summary>Optional project associated with the expense.</summary>
    public string? ProjectId { get; init; }

    /// <summary>Short explanation or merchant name.</summary>
    public required string Description { get; init; }

    /// <summary>Expense category.</summary>
    public required string Category { get; init; }

    /// <summary>Expense amount in minor currency units.</summary>
    public long AmountCents { get; init; }

    /// <summary>Three-letter currency code.</summary>
    public required string Currency { get; init; }

    /// <summary>Calendar date when the expense occurred.</summary>
    public DateOnly SpentOn { get; init; }
}

/// <summary>An expense returned by the API.</summary>
public sealed record ExpenseResponse(
    string Id,
    string? ProjectId,
    string? ProjectName,
    string Description,
    string Category,
    long AmountCents,
    string Currency,
    DateOnly SpentOn,
    DateTimeOffset CreatedAt);

public enum ExpenseCreationError
{
    None,
    ProjectNotFound,
    CurrencyMismatch,
}

public sealed record ExpenseCreationResult(ExpenseResponse? Expense, ExpenseCreationError Error);

public interface IExpenseService
{
    Task<IReadOnlyList<ExpenseResponse>> ListAsync(
        string workspaceId,
        DateOnly? from,
        DateOnly? to,
        string? category,
        CancellationToken cancellationToken);

    Task<ExpenseCreationResult> CreateAsync(
        string workspaceId,
        CreateExpenseRequest request,
        CancellationToken cancellationToken);

    Task<ExpenseResponse?> DeleteAsync(string workspaceId, string expenseId, CancellationToken cancellationToken);
}
