using System.Security.Cryptography;
using System.Text;
using Crm.Api.Common;
using Crm.Api.Data;
using Crm.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.Features.Chats;

public sealed class TelegramMessageProcessor
{
    private const string AwaitingName = "AwaitingName";
    private const string AwaitingPhone = "AwaitingPhone";
    private const string Registered = "Registered";

    private static readonly TelegramReplyMarkup ContactKeyboard = new(
        [[new TelegramKeyboardButton("Поділитися номером телефону", RequestContact: true)]],
        ResizeKeyboard: true,
        OneTimeKeyboard: true);

    private static readonly TelegramReplyMarkup RemoveKeyboard = new(RemoveKeyboard: true);

    public async Task<TelegramBotReply?> ProcessAsync(
        AppDbContext db,
        string workspaceId,
        TelegramMessage? message,
        CancellationToken cancellationToken)
    {
        if (message is null || message.Chat.Type != "private" || message.From is null || message.From.IsBot)
            return null;

        var registration = await db.TelegramRegistrations.FirstOrDefaultAsync(
            item => item.WorkspaceId == workspaceId && item.TelegramUserId == message.From.Id,
            cancellationToken);
        if (IsStartCommand(message.Text, out var startPayload))
        {
            if (!string.IsNullOrWhiteSpace(startPayload) && startPayload != "register")
            {
                var linkTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(startPayload)))
                    .ToLowerInvariant();
                var link = await db.TelegramProjectLinks.FirstOrDefaultAsync(item =>
                    item.WorkspaceId == workspaceId &&
                    item.LinkTokenHash == linkTokenHash &&
                    item.ExpiresAt > DateTime.UtcNow,
                    cancellationToken);
                if (link is null)
                    return new TelegramBotReply("Посилання недійсне або прострочене. Відкрийте актуальне посилання з CRM.");

                var now = DateTime.UtcNow;
                link.TelegramChatId = message.Chat.Id;
                link.LinkedAt = now;
                link.LastActivityAt = now;
                link.LinkTokenHash = null;
            }

            if (registration is null)
            {
                registration = new TelegramRegistration
                {
                    WorkspaceId = workspaceId,
                    TelegramUserId = message.From.Id,
                    TelegramChatId = message.Chat.Id,
                    TelegramUsername = message.From.Username,
                    State = AwaitingName,
                };
                db.TelegramRegistrations.Add(registration);
            }
            else
            {
                registration.TelegramChatId = message.Chat.Id;
                registration.TelegramUsername = message.From.Username;
            }

            return PromptForRegistration(registration.State);
        }

        if (registration is null)
            return new TelegramBotReply("Для початку реєстрації надішліть команду /start.");

        registration.TelegramUsername = message.From.Username;
        if (registration.State == AwaitingName)
            return ProcessName(registration, message.Text);
        if (registration.State == AwaitingPhone)
            return await ProcessPhoneAsync(db, registration, message, cancellationToken);

        if (registration.State != Registered || string.IsNullOrWhiteSpace(registration.ClientId))
            return new TelegramBotReply("Не вдалося завершити реєстрацію. Надішліть /start, щоб спробувати ще раз.");

        var media = ExtractMedia(message);
        if (media is not null)
        {
            if (string.IsNullOrWhiteSpace(media.Text) && string.IsNullOrWhiteSpace(message.Text))
                return new TelegramBotReply("Надішліть текстове повідомлення або медіа-файл, щоб почати чат із CRM.");
            var text = media.Text ?? message.Text?.Trim() ?? string.Empty;
            if (text.Length > 4096)
                return new TelegramBotReply("Повідомлення задовге. Надішліть текст до 4096 символів.");

            var conversation = await db.TelegramConversations.FirstOrDefaultAsync(item =>
                item.WorkspaceId == workspaceId && item.TelegramChatId == message.Chat.Id,
                cancellationToken);
            var isNewConversation = conversation is null;
            if (conversation is null)
            {
                conversation = new TelegramConversation
                {
                    WorkspaceId = workspaceId,
                    ClientId = registration.ClientId,
                    TelegramUserId = message.From.Id,
                    TelegramChatId = message.Chat.Id,
                    TelegramUsername = message.From.Username,
                };
                db.TelegramConversations.Add(conversation);
            }
            else if (!string.IsNullOrWhiteSpace(message.From.Username))
            {
                conversation.TelegramUsername = message.From.Username;
            }

            var nowAt = DateTime.UtcNow;
            conversation.LastMessageAt = nowAt;
            var author = registration.FullName ?? "Клієнт";
            db.TelegramConversationMessages.Add(new TelegramConversationMessage
            {
                WorkspaceId = workspaceId,
                ConversationId = conversation.Id,
                AuthorName = author,
                Text = text,
                MessageType = media.MessageType,
                FileId = media.FileId,
                FileName = media.FileName,
                MimeType = media.MimeType,
                FileSize = media.FileSize,
                Caption = media.Caption,
                IsFromClient = true,
                CreatedAt = nowAt,
            });

            var activeProjectLink = await db.TelegramProjectLinks
                .Where(item => item.WorkspaceId == workspaceId && item.TelegramChatId == message.Chat.Id)
                .OrderByDescending(item => item.LastActivityAt ?? item.LinkedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (activeProjectLink is not null)
            {
                activeProjectLink.LastActivityAt = nowAt;
                db.ActivityLog.Add(new ActivityLog
                {
                    WorkspaceId = workspaceId,
                    ProjectId = activeProjectLink.ProjectId,
                    EventType = "chat.message",
                    Summary = $"{author}\u001f{text}",
                    OccurredAt = nowAt,
                });
            }

            return isNewConversation
                ? new TelegramBotReply("Дякуємо за повідомлення! Чат створено, представник компанії відповість вам тут.")
                : null;
        }

        if (string.IsNullOrWhiteSpace(message.Text))
            return new TelegramBotReply("Надішліть текстове повідомлення, щоб почати чат із CRM.");
        var text2 = message.Text.Trim();
        if (text2.Length > 4096)
            return new TelegramBotReply("Повідомлення задовге. Надішліть текст до 4096 символів.");

        var conversation2 = await db.TelegramConversations.FirstOrDefaultAsync(item =>
            item.WorkspaceId == workspaceId && item.TelegramChatId == message.Chat.Id,
            cancellationToken);
        var isNewConversation2 = conversation2 is null;
        if (conversation2 is null)
        {
            conversation2 = new TelegramConversation
            {
                WorkspaceId = workspaceId,
                ClientId = registration.ClientId,
                TelegramUserId = message.From.Id,
                TelegramChatId = message.Chat.Id,
                TelegramUsername = message.From.Username,
            };
            db.TelegramConversations.Add(conversation2);
        }
        else if (!string.IsNullOrWhiteSpace(message.From.Username))
        {
            conversation2.TelegramUsername = message.From.Username;
        }

        var nowAt2 = DateTime.UtcNow;
        conversation2.LastMessageAt = nowAt2;
        var author2 = registration.FullName ?? "Клієнт";
        db.TelegramConversationMessages.Add(new TelegramConversationMessage
        {
            WorkspaceId = workspaceId,
            ConversationId = conversation2.Id,
            AuthorName = author2,
            Text = text2,
            IsFromClient = true,
            CreatedAt = nowAt2,
        });

        var activeProjectLink2 = await db.TelegramProjectLinks
            .Where(item => item.WorkspaceId == workspaceId && item.TelegramChatId == message.Chat.Id)
            .OrderByDescending(item => item.LastActivityAt ?? item.LinkedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (activeProjectLink2 is not null)
        {
            activeProjectLink2.LastActivityAt = nowAt2;
            db.ActivityLog.Add(new ActivityLog
            {
                WorkspaceId = workspaceId,
                ProjectId = activeProjectLink2.ProjectId,
                EventType = "chat.message",
                Summary = $"{author2}\u001f{text2}",
                OccurredAt = nowAt2,
            });
        }

        return isNewConversation2
            ? new TelegramBotReply("Дякуємо за повідомлення! Чат створено, представник компанії відповість вам тут.")
            : null;
    }

    private static TelegramBotReply ProcessName(TelegramRegistration registration, string? text)
    {
        var name = text?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.StartsWith("/", StringComparison.Ordinal))
            return new TelegramBotReply("Введіть, будь ласка, ім’я та прізвище текстом.");
        if (name.Length > 160)
            return new TelegramBotReply("Ім’я має містити не більше 160 символів. Спробуйте ще раз.");

        registration.FullName = name;
        registration.State = AwaitingPhone;
        return new TelegramBotReply("Тепер підтвердьте номер телефону кнопкою нижче.", ContactKeyboard);
    }

    private static async Task<TelegramBotReply> ProcessPhoneAsync(
        AppDbContext db,
        TelegramRegistration registration,
        TelegramMessage message,
        CancellationToken cancellationToken)
    {
        var contact = message.Contact;
        if (contact is null)
            return new TelegramBotReply("Надішліть свій номер за допомогою кнопки «Поділитися номером телефону».", ContactKeyboard);
        if (contact.UserId != message.From!.Id)
            return new TelegramBotReply("Потрібно поділитися власним контактом, натиснувши кнопку нижче.", ContactKeyboard);
        if (!PhoneNumber.TryNormalize(contact.PhoneNumber, out var phone))
            return new TelegramBotReply("Не вдалося розпізнати номер телефону. Перевірте номер у Telegram і спробуйте ще раз.", ContactKeyboard);

        var client = await db.Clients
            .Where(item => item.WorkspaceId == registration.WorkspaceId && item.Phone == phone)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (client is null)
        {
            client = new Client
            {
                WorkspaceId = registration.WorkspaceId,
                Name = registration.FullName!,
                Phone = phone,
                Currency = "USD",
            };
            db.Clients.Add(client);
        }

        registration.PhoneNumber = phone;
        registration.ClientId = client.Id;
        registration.State = Registered;
        registration.RegisteredAt = DateTime.UtcNow;
        return new TelegramBotReply(
            "Реєстрацію завершено. Тепер надішліть повідомлення, щоб відкрити чат із CRM.",
            RemoveKeyboard);
    }

    private static TelegramBotReply PromptForRegistration(string state) => state switch
    {
        AwaitingPhone => new TelegramBotReply("Продовжимо реєстрацію. Підтвердьте номер телефону кнопкою нижче.", ContactKeyboard),
        Registered => new TelegramBotReply("Ви вже зареєстровані. Надішліть повідомлення, щоб поспілкуватися з CRM."),
        _ => new TelegramBotReply("Вітаємо! Для реєстрації введіть, будь ласка, ім’я та прізвище."),
    };

    private static bool IsStartCommand(string? text, out string? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !string.Equals(parts[0].Split('@')[0], "/start", StringComparison.OrdinalIgnoreCase))
            return false;
        if (parts.Length == 2)
            payload = parts[1].Trim();
        return true;
    }

    private sealed record IncomingMedia(
        string MessageType,
        string? Text,
        string? FileId,
        string? FileName,
        string? MimeType,
        long? FileSize,
        string? Caption);

    private static IncomingMedia? ExtractMedia(TelegramMessage message)
    {
        if (message.Photo is { Count: > 0 })
        {
            var photo = message.Photo.OrderByDescending(p => p.FileSize ?? 0).First();
            return new IncomingMedia(
                "photo",
                message.Caption,
                photo.FileId,
                null,
                "image/jpeg",
                photo.FileSize,
                message.Caption);
        }
        if (message.Document is not null)
        {
            return new IncomingMedia(
                "document",
                message.Caption,
                message.Document.FileId,
                message.Document.FileName,
                message.Document.MimeType,
                message.Document.FileSize,
                message.Caption);
        }
        if (message.Voice is not null)
        {
            return new IncomingMedia(
                "voice",
                message.Caption,
                message.Voice.FileId,
                null,
                message.Voice.MimeType ?? "audio/ogg",
                message.Voice.FileSize,
                message.Caption);
        }
        return null;
    }
}

public sealed record TelegramBotReply(string Text, TelegramReplyMarkup? ReplyMarkup = null);
