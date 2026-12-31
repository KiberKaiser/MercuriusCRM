using Crm.Api.Data;
using Crm.Api.Domain.Entities;
using Crm.Api.Features.Chats;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Crm.Tests;

public sealed class TelegramMessageProcessorTests
{
    [Fact]
    public async Task RegistersClientAndCreatesConversationOnlyAfterFirstMessage()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.Workspaces.Add(new Workspace { Id = "workspace-1", Name = "Test workspace" });
        var existingClient = new Client
        {
            WorkspaceId = "workspace-1",
            Name = "Existing client",
            Phone = "+380501234567",
            Currency = "USD",
        };
        db.Clients.Add(existingClient);
        await db.SaveChangesAsync();

        var processor = new TelegramMessageProcessor();
        var user = new TelegramUser(12345, false, "olena", "Олена", "Коваль");
        var chat = new TelegramChat(67890, "private");

        var startReply = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(1, user, chat, "/start register", null),
            CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Contains("ім’я", startReply!.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await db.TelegramConversations.ToListAsync());

        var phonePrompt = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(2, user, chat, "Олена Коваль", null),
            CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.NotNull(phonePrompt!.ReplyMarkup?.Keyboard);

        var rejectedContact = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(3, user, chat, null, new TelegramContact("+380501234567", "Інша", null, 99999)),
            CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Contains("власним контактом", rejectedContact!.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, await db.Clients.CountAsync());

        var registeredReply = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(4, user, chat, null, new TelegramContact("+380501234567", "Олена", "Коваль", user.Id)),
            CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Contains("Реєстрацію завершено", registeredReply!.Text);
        Assert.True(registeredReply.ReplyMarkup?.RemoveKeyboard);
        Assert.Empty(await db.TelegramConversations.ToListAsync());

        var firstMessageReply = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(5, user, chat, "Потрібна консультація", null),
            CancellationToken.None);
        await db.SaveChangesAsync();

        var conversation = await db.TelegramConversations.SingleAsync();
        Assert.Equal(existingClient.Id, conversation.ClientId);
        Assert.Equal("olena", conversation.TelegramUsername);
        Assert.Contains("Чат створено", firstMessageReply!.Text);
        Assert.Equal("Потрібна консультація", (await db.TelegramConversationMessages.SingleAsync()).Text);

        var subsequentReply = await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(6, user, chat, "Дякую", null),
            CancellationToken.None);
        await db.SaveChangesAsync();

        Assert.Null(subsequentReply);
        Assert.Equal(2, await db.TelegramConversationMessages.CountAsync());
        Assert.Equal(1, await db.Clients.CountAsync());

        var newUser = new TelegramUser(22345, false, "new_client", "Новий", "Клієнт");
        var newChat = new TelegramChat(33445, "private");
        await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(7, newUser, newChat, "/start register", null),
            CancellationToken.None);
        await db.SaveChangesAsync();
        await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(8, newUser, newChat, "Новий Клієнт", null),
            CancellationToken.None);
        await db.SaveChangesAsync();
        await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(9, newUser, newChat, null, new TelegramContact("+380671234567", "Новий", "Клієнт", newUser.Id)),
            CancellationToken.None);
        await db.SaveChangesAsync();

        var createdClient = await db.Clients.SingleAsync(item => item.Phone == "+380671234567");
        Assert.Equal("Новий Клієнт", createdClient.Name);
        Assert.Equal(1, await db.TelegramConversations.CountAsync());

        await processor.ProcessAsync(
            db,
            "workspace-1",
            new TelegramMessage(10, newUser, newChat, "Перший запит", null),
            CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Equal(2, await db.TelegramConversations.CountAsync());
    }

    [Theory]
    [InlineData("+380 (50) 123-45-67", "+380501234567")]
    [InlineData("00380501234567", "+380501234567")]
    [InlineData("12", null)]
    public void NormalizesInternationalPhoneNumbers(string input, string? expected)
    {
        var isValid = Crm.Api.Common.PhoneNumber.TryNormalize(input, out var normalized);

        Assert.Equal(expected is not null, isValid);
        Assert.Equal(expected ?? string.Empty, normalized);
    }
}
