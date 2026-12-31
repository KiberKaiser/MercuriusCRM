using Crm.Api.Data;
using Crm.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.Features.Expenses;

public sealed class ExpenseService(AppDbContext db) : IExpenseService
{
    public async Task<IReadOnlyList<ExpenseResponse>> ListAsync(
        string workspaceId,
        DateOnly? from,
        DateOnly? to,
        string? category,
        CancellationToken cancellationToken)
    {
        var query = db.Expenses.AsNoTracking().Where(expense => expense.WorkspaceId == workspaceId);
        if (from is not null) query = query.Where(expense => expense.SpentOn >= from);
        if (to is not null) query = query.Where(expense => expense.SpentOn <= to);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(expense => expense.Category == category);
        var expenses = await query
            .OrderByDescending(expense => expense.SpentOn)
            .ThenBy(expense => expense.Description)
            .Select(expense => new
            {
                Expense = expense,
                ProjectName = db.Projects
                    .Where(project => project.Id == expense.ProjectId && project.WorkspaceId == workspaceId)
                    .Select(project => project.Name)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        return expenses.Select(item => ToResponse(item.Expense, item.ProjectName)).ToList();
    }

    public async Task<ExpenseCreationResult> CreateAsync(
        string workspaceId,
        CreateExpenseRequest request,
        CancellationToken cancellationToken)
    {
        Project? project = null;
        if (request.ProjectId is not null)
        {
            project = await db.Projects.FirstOrDefaultAsync(
                item => item.Id == request.ProjectId && item.WorkspaceId == workspaceId,
                cancellationToken);
            if (project is null) return new ExpenseCreationResult(null, ExpenseCreationError.ProjectNotFound);
            if (!string.Equals(project.Currency, request.Currency, StringComparison.OrdinalIgnoreCase))
                return new ExpenseCreationResult(null, ExpenseCreationError.CurrencyMismatch);
        }

        var expense = new Expense
        {
            WorkspaceId = workspaceId,
            ProjectId = project?.Id,
            Description = request.Description.Trim(),
            Category = request.Category,
            AmountCents = request.AmountCents,
            Currency = request.Currency.ToUpperInvariant(),
            SpentOn = request.SpentOn,
            CreatedAt = DateTime.UtcNow,
        };
        db.Expenses.Add(expense);
        db.ActivityLog.Add(new ActivityLog
        {
            WorkspaceId = workspaceId,
            ProjectId = project?.Id,
            EventType = "expense.created",
            Summary = $"Expense recorded: {expense.Category}",
            OccurredAt = expense.CreatedAt,
        });
        await db.SaveChangesAsync(cancellationToken);
        return new ExpenseCreationResult(ToResponse(expense, project?.Name), ExpenseCreationError.None);
    }

    public async Task<ExpenseResponse?> DeleteAsync(string workspaceId, string expenseId, CancellationToken cancellationToken)
    {
        var expense = await db.Expenses.FirstOrDefaultAsync(
            item => item.Id == expenseId && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (expense is null) return null;
        var projectName = expense.ProjectId is null
            ? null
            : await db.Projects.Where(project => project.Id == expense.ProjectId && project.WorkspaceId == workspaceId)
                .Select(project => project.Name)
                .FirstOrDefaultAsync(cancellationToken);
        var response = ToResponse(expense, projectName);
        db.Expenses.Remove(expense);
        db.ActivityLog.Add(new ActivityLog
        {
            WorkspaceId = workspaceId,
            ProjectId = expense.ProjectId,
            EventType = "expense.deleted",
            Summary = $"Expense removed: {expense.Category}",
            OccurredAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(cancellationToken);
        return response;
    }

    private static ExpenseResponse ToResponse(Expense expense, string? projectName) => new(
        expense.Id,
        expense.ProjectId,
        projectName,
        expense.Description,
        expense.Category,
        expense.AmountCents,
        expense.Currency,
        expense.SpentOn,
        new DateTimeOffset(expense.CreatedAt, TimeSpan.Zero));
}
