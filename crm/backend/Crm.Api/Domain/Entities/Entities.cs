using Microsoft.AspNetCore.Identity;

namespace Crm.Api.Domain.Entities;

public sealed class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? WorkspaceId { get; set; }
    public string Role { get; set; } = "Owner";
}

public sealed class Workspace
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public int WeeklyCapacityHours { get; set; } = 40;
    public long InvoiceCounter { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Client
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Company { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Proposal
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public string Currency { get; set; } = "USD";
    public long TotalCents { get; set; }
    public DateOnly? Deadline { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ProposalItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProposalId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public decimal Quantity { get; set; } = 1;
    public long UnitPriceCents { get; set; }
    public long AmountCents { get; set; }
}

public sealed class Project
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Discussion";
    public string BillingType { get; set; } = "Hourly";
    public string Currency { get; set; } = "USD";
    public long BudgetCents { get; set; }
    public long RateCents { get; set; }
    public decimal? HourLimit { get; set; }
    public DateOnly? Deadline { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ProjectMember
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public long CostRateCents { get; set; }
    public long ClientRateCents { get; set; }
}

public sealed class ProjectMilestone
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long AmountCents { get; set; }
    public string Status { get; set; } = "Planned";
    public DateOnly? DueOn { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}

public sealed class RetainerPeriod
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public DateOnly StartOn { get; set; }
    public DateOnly EndOn { get; set; }
    public long AmountCents { get; set; }
    public decimal HoursIncluded { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Invitation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Executor";
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(7);
    public DateTime? AcceptedAt { get; set; }
}

public sealed class TimeEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public decimal Hours { get; set; }
    public long RateCents { get; set; }
    public bool IsBillable { get; set; } = true;
    public bool IsConfirmed { get; set; } = true;
    public string? InvoiceId { get; set; }
}

public sealed class Invoice
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? ProjectId { get; set; }
    public string? MilestoneId { get; set; }
    public string? RetainerPeriodId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public string Currency { get; set; } = "USD";
    public long TotalCents { get; set; }
    public DateOnly IssuedOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly DueOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14));
    public string PublicToken { get; set; } = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    public DateTime? ViewedAt { get; set; }
}

public sealed class Payment
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string InvoiceId { get; set; } = string.Empty;
    public long AmountCents { get; set; }
    public string Currency { get; set; } = "USD";
    public DateOnly PaidOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public string? Note { get; set; }
}

public sealed class Expense
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string? ProjectId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Other";
    public long AmountCents { get; set; }
    public string Currency { get; set; } = "USD";
    public DateOnly SpentOn { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ActivityLog
{
    public long Id { get; set; }
    public string WorkspaceId { get; set; } = string.Empty;
    public string? ProjectId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public sealed class TelegramBotConfiguration
{
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProtectedBotToken { get; set; } = string.Empty;
    public string BotUsername { get; set; } = string.Empty;
    public long LastUpdateId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class TelegramProjectLink
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string? LinkTokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public long? TelegramChatId { get; set; }
    public DateTime? LinkedAt { get; set; }
    public DateTime? LastActivityAt { get; set; }
}

public sealed class TelegramRegistration
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public long TelegramUserId { get; set; }
    public long TelegramChatId { get; set; }
    public string? TelegramUsername { get; set; }
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string State { get; set; } = "AwaitingName";
    public string? ClientId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RegisteredAt { get; set; }
}

public sealed class TelegramConversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string WorkspaceId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public long TelegramUserId { get; set; }
    public long TelegramChatId { get; set; }
    public string? TelegramUsername { get; set; }
    public string? Label { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;
}

public sealed class TelegramConversationMessage
{
    public long Id { get; set; }
    public string WorkspaceId { get; set; } = string.Empty;
    public string ConversationId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string MessageType { get; set; } = "text";
    public string? FileId { get; set; }
    public string? FileName { get; set; }
    public string? MimeType { get; set; }
    public long? FileSize { get; set; }
    public string? Caption { get; set; }
    public bool IsFromClient { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
