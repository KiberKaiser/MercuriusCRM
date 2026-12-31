using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crm.Api.Features.Chats;

internal static class TelegramTokenProtection
{
    public const string Purpose = "MercuriusCRM.TelegramBotToken.v1";
}

public interface ITelegramBotApi
{
    Task<TelegramBotIdentity> GetBotIdentityAsync(string token, CancellationToken cancellationToken);
    Task<TelegramWebhookInfo> GetWebhookInfoAsync(string token, CancellationToken cancellationToken);
    Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(string token, long offset, CancellationToken cancellationToken);
    Task SendMessageAsync(string token, long chatId, string text, TelegramReplyMarkup? replyMarkup, CancellationToken cancellationToken);
    Task SendPhotoAsync(string token, long chatId, Stream content, string fileName, string? caption, CancellationToken cancellationToken);
    Task SendDocumentAsync(string token, long chatId, Stream content, string fileName, string? mimeType, string? caption, CancellationToken cancellationToken);
    Task SendVoiceAsync(string token, long chatId, Stream content, string fileName, string? caption, CancellationToken cancellationToken);
    Task<TelegramFile> GetFileAsync(string token, string fileId, CancellationToken cancellationToken);
    Task<byte[]> DownloadFileAsync(string token, string filePath, CancellationToken cancellationToken);
}

public sealed class TelegramBotApi(HttpClient httpClient, ILogger<TelegramBotApi> logger) : ITelegramBotApi
{
    public Task<TelegramBotIdentity> GetBotIdentityAsync(string token, CancellationToken cancellationToken) =>
        GetResultAsync<TelegramBotIdentity>(token, "getMe", cancellationToken);

    public Task<TelegramWebhookInfo> GetWebhookInfoAsync(string token, CancellationToken cancellationToken) =>
        GetResultAsync<TelegramWebhookInfo>(token, "getWebhookInfo", cancellationToken);

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(string token, long offset, CancellationToken cancellationToken)
    {
        var updates = await GetResultAsync<List<TelegramUpdate>>(token, $"getUpdates?offset={offset}&timeout=0&allowed_updates=%5B%22message%22%5D", cancellationToken);
        return updates;
    }

    public async Task SendMessageAsync(
        string token,
        long chatId,
        string text,
        TelegramReplyMarkup? replyMarkup,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            token,
            "sendMessage",
            new TelegramSendMessageRequest(chatId, text, replyMarkup),
            cancellationToken);
        await ReadResultAsync<JsonElement>(response, cancellationToken);
    }

    public Task SendPhotoAsync(string token, long chatId, Stream content, string fileName, string? caption, CancellationToken cancellationToken) =>
        SendMediaAsync(token, chatId, "sendPhoto", "photo", content, fileName, "image/jpeg", caption, cancellationToken);

    public Task SendDocumentAsync(string token, long chatId, Stream content, string fileName, string? mimeType, string? caption, CancellationToken cancellationToken) =>
        SendMediaAsync(token, chatId, "sendDocument", "document", content, fileName, mimeType, caption, cancellationToken);

    public Task SendVoiceAsync(string token, long chatId, Stream content, string fileName, string? caption, CancellationToken cancellationToken) =>
        SendMediaAsync(token, chatId, "sendVoice", "voice", content, fileName, "audio/ogg", caption, cancellationToken);

    public Task<TelegramFile> GetFileAsync(string token, string fileId, CancellationToken cancellationToken) =>
        GetResultAsync<TelegramFile>(token, $"getFile?file_id={Uri.EscapeDataString(fileId)}", cancellationToken);

    public async Task<byte[]> DownloadFileAsync(string token, string filePath, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"https://api.telegram.org/file/bot{token}/{filePath}", cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new TelegramBotApiException("Failed to download Telegram media.", statusCode: StatusCodes.Status502BadGateway);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private async Task<T> GetResultAsync<T>(string token, string method, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, token, method, null, cancellationToken);
        return await ReadResultAsync<T>(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string token, string endpoint, object? body, CancellationToken cancellationToken)
    {
        var requestUri = $"https://api.telegram.org/bot{token}/{endpoint}";
        try
        {
            if (method == HttpMethod.Get)
                return await httpClient.GetAsync(requestUri, cancellationToken);
            return await httpClient.PostAsJsonAsync(requestUri, body, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Telegram API request failed ({FailureType}).", exception.GetType().Name);
            throw new TelegramBotApiException("Telegram API is unavailable.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Telegram API request timed out ({FailureType}).", exception.GetType().Name);
            throw new TelegramBotApiException("Telegram API request timed out.", exception);
        }
    }

    private async Task SendMediaAsync(
        string token,
        long chatId,
        string endpoint,
        string fieldName,
        Stream content,
        string fileName,
        string? mimeType,
        string? caption,
        CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(chatId.ToString()), "chat_id");
        if (!string.IsNullOrWhiteSpace(caption))
            form.Add(new StringContent(caption), "caption");
        var streamContent = new StreamContent(content);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mimeType ?? "application/octet-stream");
        form.Add(streamContent, fieldName, fileName);

        var requestUri = $"https://api.telegram.org/bot{token}/{endpoint}";
        try
        {
            using var response = await httpClient.PostAsync(requestUri, form, cancellationToken);
            await ReadResultAsync<JsonElement>(response, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Telegram API media request failed ({FailureType}).", exception.GetType().Name);
            throw new TelegramBotApiException("Telegram API is unavailable.", exception);
        }
    }

    private static async Task<T> ReadResultAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var statusCode = response.StatusCode == HttpStatusCode.Unauthorized
                ? (int)HttpStatusCode.BadRequest
                : (int)HttpStatusCode.BadGateway;
            throw new TelegramBotApiException($"Telegram API returned HTTP {(int)response.StatusCode}.", statusCode: statusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<TelegramApiResponse>(cancellationToken: cancellationToken);
        if (result is null || !result.Ok || result.Result.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            var statusCode = result?.ErrorCode == (int)HttpStatusCode.Unauthorized
                ? (int)HttpStatusCode.BadRequest
                : (int)HttpStatusCode.BadGateway;
            throw new TelegramBotApiException("Telegram rejected the request.", statusCode: statusCode);
        }
        try
        {
            var value = result.Result.Deserialize<T>();
            if (value is null)
                throw new TelegramBotApiException("Telegram returned an invalid response.");
            return value;
        }
        catch (JsonException exception)
        {
            throw new TelegramBotApiException("Telegram returned an invalid response.", exception);
        }
    }

    private sealed record TelegramApiResponse(
        [property: JsonPropertyName("ok")] bool Ok,
        [property: JsonPropertyName("result")] JsonElement Result,
        [property: JsonPropertyName("error_code")] int? ErrorCode);

    private sealed record TelegramSendMessageRequest(
        [property: JsonPropertyName("chat_id")] long ChatId,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("reply_markup"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        TelegramReplyMarkup? ReplyMarkup);
}

public sealed record TelegramReplyMarkup(
    [property: JsonPropertyName("keyboard"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<IReadOnlyList<TelegramKeyboardButton>>? Keyboard = null,
    [property: JsonPropertyName("resize_keyboard"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? ResizeKeyboard = null,
    [property: JsonPropertyName("one_time_keyboard"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? OneTimeKeyboard = null,
    [property: JsonPropertyName("remove_keyboard"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? RemoveKeyboard = null);

public sealed record TelegramKeyboardButton(
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("request_contact"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? RequestContact = null);

public sealed record TelegramBotIdentity(
    [property: JsonPropertyName("username")] string? Username);

public sealed record TelegramWebhookInfo(
    [property: JsonPropertyName("url")] string Url);

public sealed record TelegramUpdate(
    [property: JsonPropertyName("update_id")] long UpdateId,
    [property: JsonPropertyName("message")] TelegramMessage? Message);

public sealed record TelegramFile(
    [property: JsonPropertyName("file_id")] string? FileId,
    [property: JsonPropertyName("file_path")] string? FilePath,
    [property: JsonPropertyName("file_size")] long? FileSize);

public sealed record TelegramMessage(
    [property: JsonPropertyName("message_id")] long MessageId,
    [property: JsonPropertyName("from")] TelegramUser? From,
    [property: JsonPropertyName("chat")] TelegramChat Chat,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("contact")] TelegramContact? Contact,
    [property: JsonPropertyName("photo")] IReadOnlyList<TelegramPhotoSize>? Photo = null,
    [property: JsonPropertyName("document")] TelegramDocument? Document = null,
    [property: JsonPropertyName("voice")] TelegramVoice? Voice = null,
    [property: JsonPropertyName("caption")] string? Caption = null);

public sealed record TelegramPhotoSize(
    [property: JsonPropertyName("file_id")] string FileId,
    [property: JsonPropertyName("file_unique_id")] string FileUniqueId,
    [property: JsonPropertyName("width")] int Width,
    [property: JsonPropertyName("height")] int Height,
    [property: JsonPropertyName("file_size")] long? FileSize);

public sealed record TelegramDocument(
    [property: JsonPropertyName("file_id")] string FileId,
    [property: JsonPropertyName("file_unique_id")] string FileUniqueId,
    [property: JsonPropertyName("file_name")] string? FileName,
    [property: JsonPropertyName("mime_type")] string? MimeType,
    [property: JsonPropertyName("file_size")] long? FileSize);

public sealed record TelegramVoice(
    [property: JsonPropertyName("file_id")] string FileId,
    [property: JsonPropertyName("file_unique_id")] string FileUniqueId,
    [property: JsonPropertyName("duration")] int Duration,
    [property: JsonPropertyName("mime_type")] string? MimeType,
    [property: JsonPropertyName("file_size")] long? FileSize);

public sealed record TelegramUser(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("is_bot")] bool IsBot,
    [property: JsonPropertyName("username")] string? Username,
    [property: JsonPropertyName("first_name")] string? FirstName,
    [property: JsonPropertyName("last_name")] string? LastName);

public sealed record TelegramContact(
    [property: JsonPropertyName("phone_number")] string PhoneNumber,
    [property: JsonPropertyName("first_name")] string FirstName,
    [property: JsonPropertyName("last_name")] string? LastName,
    [property: JsonPropertyName("user_id")] long? UserId);

public sealed record TelegramChat(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("type")] string Type);

internal sealed class TelegramBotApiException(string message, Exception? innerException = null, int statusCode = (int)HttpStatusCode.BadGateway)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
