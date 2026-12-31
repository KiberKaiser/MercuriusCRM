using Crm.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Crm.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<ProposalItem> ProposalItems => Set<ProposalItem>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<RetainerPeriod> RetainerPeriods => Set<RetainerPeriod>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ActivityLog> ActivityLog => Set<ActivityLog>();
    public DbSet<TelegramBotConfiguration> TelegramBotConfigurations => Set<TelegramBotConfiguration>();
    public DbSet<TelegramProjectLink> TelegramProjectLinks => Set<TelegramProjectLink>();
    public DbSet<TelegramRegistration> TelegramRegistrations => Set<TelegramRegistration>();
    public DbSet<TelegramConversation> TelegramConversations => Set<TelegramConversation>();
    public DbSet<TelegramConversationMessage> TelegramConversationMessages => Set<TelegramConversationMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<AppUser>().ToTable("users");
        builder.Entity<AppUser>().Property(user => user.FirstName).HasMaxLength(100);
        builder.Entity<AppUser>().Property(user => user.LastName).HasMaxLength(100);
        builder.Entity<AppUser>().Property(user => user.Role).HasMaxLength(32);
        builder.Entity<AppUser>().HasOne<Workspace>().WithMany().HasForeignKey(user => user.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Workspace>().ToTable("workspaces");
        builder.Entity<Workspace>().HasKey(workspace => workspace.Id);
        builder.Entity<Workspace>().Property(workspace => workspace.Name).HasMaxLength(120).IsRequired();
        builder.Entity<Client>().ToTable("clients");
        builder.Entity<Client>().HasOne<Workspace>().WithMany().HasForeignKey(client => client.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Client>().HasIndex(client => new { client.WorkspaceId, client.Name });
        builder.Entity<Client>().HasIndex(client => new { client.WorkspaceId, client.Phone }).HasFilter("\"phone\" IS NOT NULL");
        builder.Entity<Client>().Property(client => client.Currency).HasMaxLength(3).IsRequired();
        builder.Entity<Client>().Property(client => client.Phone).HasMaxLength(32);
        builder.Entity<Proposal>().ToTable("proposals");
        builder.Entity<Proposal>().HasOne<Workspace>().WithMany().HasForeignKey(proposal => proposal.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Proposal>().HasOne<Client>().WithMany().HasForeignKey(proposal => proposal.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Proposal>().HasOne<Project>().WithMany().HasForeignKey(proposal => proposal.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Proposal>().HasIndex(proposal => new { proposal.WorkspaceId, proposal.Status });
        builder.Entity<Proposal>().HasIndex(proposal => proposal.ProjectId).IsUnique().HasFilter("\"project_id\" IS NOT NULL");
        builder.Entity<Proposal>().Property(proposal => proposal.Name).HasMaxLength(160).IsRequired();
        builder.Entity<Proposal>().Property(proposal => proposal.Status).HasMaxLength(16).IsRequired();
        builder.Entity<Proposal>().Property(proposal => proposal.Currency).HasMaxLength(3).IsRequired();
        builder.Entity<ProposalItem>().ToTable("proposal_items");
        builder.Entity<ProposalItem>().HasOne<Workspace>().WithMany().HasForeignKey(item => item.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProposalItem>().HasOne<Proposal>().WithMany().HasForeignKey(item => item.ProposalId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProposalItem>().HasIndex(item => new { item.WorkspaceId, item.ProposalId, item.SortOrder });
        builder.Entity<ProposalItem>().Property(item => item.Name).HasMaxLength(160).IsRequired();
        builder.Entity<ProposalItem>().Property(item => item.Quantity).HasPrecision(10, 2);
        builder.Entity<Project>().ToTable("projects");
        builder.Entity<Project>().HasOne<Workspace>().WithMany().HasForeignKey(project => project.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Project>().HasOne<Client>().WithMany().HasForeignKey(project => project.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Project>().HasIndex(project => new { project.WorkspaceId, project.Status });
        builder.Entity<Project>().Property(project => project.Status).HasMaxLength(24).IsRequired();
        builder.Entity<Project>().Property(project => project.BillingType).HasMaxLength(16).IsRequired();
        builder.Entity<Project>().Property(project => project.Currency).HasMaxLength(3).IsRequired();
        builder.Entity<ProjectMember>().ToTable("project_members");
        builder.Entity<ProjectMember>().HasOne<Workspace>().WithMany().HasForeignKey(member => member.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectMember>().HasOne<Project>().WithMany().HasForeignKey(member => member.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectMember>().HasOne<AppUser>().WithMany().HasForeignKey(member => member.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectMember>().HasIndex(member => new { member.ProjectId, member.UserId }).IsUnique();
        builder.Entity<ProjectMilestone>().ToTable("project_milestones");
        builder.Entity<ProjectMilestone>().HasOne<Workspace>().WithMany().HasForeignKey(milestone => milestone.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectMilestone>().HasOne<Project>().WithMany().HasForeignKey(milestone => milestone.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ProjectMilestone>().Property(milestone => milestone.Name).HasMaxLength(160).IsRequired();
        builder.Entity<ProjectMilestone>().Property(milestone => milestone.Status).HasMaxLength(16).IsRequired();
        builder.Entity<ProjectMilestone>().HasIndex(milestone => new { milestone.WorkspaceId, milestone.ProjectId });
        builder.Entity<RetainerPeriod>().ToTable("retainer_periods");
        builder.Entity<RetainerPeriod>().HasOne<Workspace>().WithMany().HasForeignKey(period => period.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<RetainerPeriod>().HasOne<Project>().WithMany().HasForeignKey(period => period.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<RetainerPeriod>().HasIndex(period => new { period.ProjectId, period.StartOn }).IsUnique();
        builder.Entity<RetainerPeriod>().Property(period => period.HoursIncluded).HasPrecision(10, 2);
        builder.Entity<Invitation>().ToTable("invitations");
        builder.Entity<Invitation>().HasOne<Workspace>().WithMany().HasForeignKey(invitation => invitation.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invitation>().HasIndex(invitation => new { invitation.WorkspaceId, invitation.Email, invitation.AcceptedAt });
        builder.Entity<TimeEntry>().ToTable("time_entries");
        builder.Entity<TimeEntry>().HasOne<Workspace>().WithMany().HasForeignKey(entry => entry.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TimeEntry>().HasOne<Project>().WithMany().HasForeignKey(entry => entry.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TimeEntry>().HasOne<AppUser>().WithMany().HasForeignKey(entry => entry.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TimeEntry>().HasIndex(entry => new { entry.WorkspaceId, entry.StartedAt });
        builder.Entity<TimeEntry>().HasIndex(entry => entry.UserId).IsUnique().HasFilter("\"ended_at\" IS NULL");
        builder.Entity<TimeEntry>().Property(entry => entry.Hours).HasPrecision(10, 2);
        builder.Entity<Invoice>().ToTable("invoices");
        builder.Entity<Invoice>().HasOne<Workspace>().WithMany().HasForeignKey(invoice => invoice.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>().HasOne<Client>().WithMany().HasForeignKey(invoice => invoice.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>().HasOne<Project>().WithMany().HasForeignKey(invoice => invoice.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>().HasOne<ProjectMilestone>().WithMany().HasForeignKey(invoice => invoice.MilestoneId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>().HasOne<RetainerPeriod>().WithMany().HasForeignKey(invoice => invoice.RetainerPeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>().HasIndex(invoice => new { invoice.WorkspaceId, invoice.Number }).IsUnique();
        builder.Entity<Invoice>().HasIndex(invoice => invoice.MilestoneId).IsUnique();
        builder.Entity<Invoice>().HasIndex(invoice => invoice.RetainerPeriodId).IsUnique();
        builder.Entity<Invoice>().HasIndex(invoice => invoice.PublicToken).IsUnique();
        builder.Entity<Invoice>().Property(invoice => invoice.Status).HasMaxLength(16).IsRequired();
        builder.Entity<Invoice>().Property(invoice => invoice.Currency).HasMaxLength(3).IsRequired();
        builder.Entity<Payment>().ToTable("payments");
        builder.Entity<Payment>().HasOne<Workspace>().WithMany().HasForeignKey(payment => payment.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payment>().HasOne<Invoice>().WithMany().HasForeignKey(payment => payment.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payment>().HasIndex(payment => new { payment.WorkspaceId, payment.PaidOn });
        builder.Entity<Expense>().ToTable("expenses");
        builder.Entity<Expense>().HasOne<Workspace>().WithMany().HasForeignKey(expense => expense.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Expense>().HasOne<Project>().WithMany().HasForeignKey(expense => expense.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Expense>().HasIndex(expense => new { expense.WorkspaceId, expense.SpentOn });
        builder.Entity<Expense>().Property(expense => expense.Description).HasMaxLength(200).IsRequired();
        builder.Entity<Expense>().Property(expense => expense.Category).HasMaxLength(24).IsRequired();
        builder.Entity<Expense>().Property(expense => expense.Currency).HasMaxLength(3).IsRequired();
        builder.Entity<ActivityLog>().ToTable("activity_log");
        builder.Entity<ActivityLog>().HasOne<Workspace>().WithMany().HasForeignKey(activity => activity.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ActivityLog>().HasOne<Project>().WithMany().HasForeignKey(activity => activity.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ActivityLog>().HasIndex(activity => new { activity.WorkspaceId, activity.OccurredAt });
        builder.Entity<ActivityLog>().Property(activity => activity.Id).ValueGeneratedOnAdd();
        builder.Entity<TelegramBotConfiguration>().ToTable("telegram_bot_configurations");
        builder.Entity<TelegramBotConfiguration>().HasKey(configuration => configuration.WorkspaceId);
        builder.Entity<TelegramBotConfiguration>().HasOne<Workspace>().WithMany().HasForeignKey(configuration => configuration.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramBotConfiguration>().HasIndex(configuration => configuration.BotUsername).IsUnique();
        builder.Entity<TelegramBotConfiguration>().Property(configuration => configuration.ProtectedBotToken).IsRequired();
        builder.Entity<TelegramBotConfiguration>().Property(configuration => configuration.BotUsername).HasMaxLength(64).IsRequired();
        builder.Entity<TelegramProjectLink>().ToTable("telegram_project_links");
        builder.Entity<TelegramProjectLink>().HasOne<Workspace>().WithMany().HasForeignKey(link => link.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramProjectLink>().HasOne<Project>().WithMany().HasForeignKey(link => link.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramProjectLink>().HasIndex(link => link.ProjectId).IsUnique();
        builder.Entity<TelegramProjectLink>().HasIndex(link => link.LinkTokenHash).IsUnique();
        builder.Entity<TelegramProjectLink>().HasIndex(link => new { link.WorkspaceId, link.TelegramChatId, link.LastActivityAt });
        builder.Entity<TelegramRegistration>().ToTable("telegram_registrations");
        builder.Entity<TelegramRegistration>().HasOne<Workspace>().WithMany().HasForeignKey(registration => registration.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramRegistration>().HasOne<Client>().WithMany().HasForeignKey(registration => registration.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramRegistration>().HasIndex(registration => new { registration.WorkspaceId, registration.TelegramUserId }).IsUnique();
        builder.Entity<TelegramRegistration>().HasIndex(registration => new { registration.WorkspaceId, registration.TelegramChatId }).IsUnique();
        builder.Entity<TelegramRegistration>().Property(registration => registration.State).HasMaxLength(24).IsRequired();
        builder.Entity<TelegramRegistration>().Property(registration => registration.FullName).HasMaxLength(160);
        builder.Entity<TelegramRegistration>().Property(registration => registration.PhoneNumber).HasMaxLength(32);
        builder.Entity<TelegramConversation>().ToTable("telegram_conversations");
        builder.Entity<TelegramConversation>().HasOne<Workspace>().WithMany().HasForeignKey(conversation => conversation.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramConversation>().HasOne<Client>().WithMany().HasForeignKey(conversation => conversation.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramConversation>().HasIndex(conversation => new { conversation.WorkspaceId, conversation.TelegramChatId }).IsUnique();
        builder.Entity<TelegramConversation>().HasIndex(conversation => new { conversation.WorkspaceId, conversation.LastMessageAt });
        builder.Entity<TelegramConversation>().Property(conversation => conversation.TelegramUsername).HasMaxLength(32);
        builder.Entity<TelegramConversation>().Property(conversation => conversation.Label).HasMaxLength(80);
        builder.Entity<TelegramConversationMessage>().ToTable("telegram_conversation_messages");
        builder.Entity<TelegramConversationMessage>().HasOne<Workspace>().WithMany().HasForeignKey(message => message.WorkspaceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramConversationMessage>().HasOne<TelegramConversation>().WithMany().HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TelegramConversationMessage>().HasIndex(message => new { message.ConversationId, message.CreatedAt });
        builder.Entity<TelegramConversationMessage>().Property(message => message.AuthorName).HasMaxLength(160).IsRequired();
        builder.Entity<TelegramConversationMessage>().Property(message => message.Text).HasMaxLength(4096).IsRequired();
        builder.Entity<TelegramConversationMessage>().Property(message => message.MessageType).HasMaxLength(16).IsRequired();
        builder.Entity<TelegramConversationMessage>().Property(message => message.FileId).HasMaxLength(256);
        builder.Entity<TelegramConversationMessage>().Property(message => message.FileName).HasMaxLength(256);
        builder.Entity<TelegramConversationMessage>().Property(message => message.MimeType).HasMaxLength(128);
        builder.Entity<TelegramConversationMessage>().Property(message => message.Caption).HasMaxLength(1024);

        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
        }
    }

    private static string ToSnakeCase(string value)
    {
        var result = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character) && index > 0) result.Append('_');
            result.Append(char.ToLowerInvariant(character));
        }
        return result.ToString();
    }
}