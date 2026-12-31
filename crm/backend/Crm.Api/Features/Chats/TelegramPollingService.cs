using System.Security.Cryptography;
using System.Text.Json;
using Crm.Api.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.Features.Chats;

public sealed class TelegramPollingService(
    IServiceScopeFactory scopeFactory,
    ITelegramBotApi telegramApi,
    TelegramMessageProcessor messageProcessor,
    IDataProtectionProvider protectionProvider,
    ILogger<TelegramPollingService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);
    private readonly Dictionary<string, DateTime> _retryAfter = new();
    private readonly IDataProtector _protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var workspaces = await GetConfiguredWorkspacesAsync(stoppingToken);
                foreach (var workspaceId in workspaces)
                {
                    if (_retryAfter.TryGetValue(workspaceId, out var retryAt) && retryAt > DateTime.UtcNow)
                        continue;

                    try
                    {
                        await PollWorkspaceAsync(workspaceId, stoppingToken);
                        _retryAfter.Remove(workspaceId);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception exception) when (IsTelegramPollingFailure(exception))
                    {
                        _retryAfter[workspaceId] = DateTime.UtcNow.Add(RetryDelay);
                        logger.LogWarning(
                            "Telegram polling failed for workspace {WorkspaceId} ({FailureType}); retrying later.",
                            workspaceId,
                            exception.GetType().Name);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception) when (IsTelegramPollingFailure(exception))
            {
                logger.LogWarning("Telegram polling cycle failed ({FailureType}).", exception.GetType().Name);
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task<IReadOnlyList<string>> GetConfiguredWorkspacesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.TelegramBotConfigurations.AsNoTracking()
            .Select(configuration => configuration.WorkspaceId)
            .ToListAsync(cancellationToken);
    }

    private async Task PollWorkspaceAsync(string workspaceId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configuration = await db.TelegramBotConfigurations
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is null)
            return;

        var token = _protector.Unprotect(configuration.ProtectedBotToken);
        var updates = await telegramApi.GetUpdatesAsync(token, configuration.LastUpdateId + 1, cancellationToken);
        foreach (var update in updates.OrderBy(item => item.UpdateId))
        {
            var response = await messageProcessor.ProcessAsync(db, workspaceId, update.Message, cancellationToken);
            configuration.LastUpdateId = update.UpdateId;
            await db.SaveChangesAsync(cancellationToken);
            if (response is not null && update.Message is not null)
                await telegramApi.SendMessageAsync(
                    token,
                    update.Message.Chat.Id,
                    response.Text,
                    response.ReplyMarkup,
                    cancellationToken);
        }
    }

    private static bool IsTelegramPollingFailure(Exception exception) =>
        exception is HttpRequestException or JsonException or TelegramBotApiException or CryptographicException
            or DbUpdateException or SqliteException or InvalidOperationException or OperationCanceledException;
}
