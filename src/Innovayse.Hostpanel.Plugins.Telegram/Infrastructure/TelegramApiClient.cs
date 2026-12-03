using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Telegram.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure;

/// <summary>
/// Calls the Telegram Bot API (<c>https://api.telegram.org/bot&lt;token&gt;/&lt;method&gt;</c>) with JSON bodies. Every
/// call goes only to <see cref="TelegramEndpoint.BaseAddress"/>, is bounded in time and size through
/// <see cref="PluginHttp"/>, and fails with a <see cref="TelegramApiException"/> whose message holds no token, address,
/// chat id, message text or Telegram text. The request address carries the token, so it is never logged or rethrown:
/// <see cref="PluginHttp"/> replaces every transport exception, whose message could name the address, with its own.
/// </summary>
internal sealed class TelegramApiClient : ITelegramApi
{
    /// <summary>The name of the send operation in a failure.</summary>
    private const string SendOperation = "send message";

    /// <summary>The name of the bot read in a failure.</summary>
    private const string GetMeOperation = "read bot";

    /// <summary>The media type of a JSON body.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>HTTP client every call is sent on.</summary>
    private readonly HttpClient _http;

    /// <summary>The SDK helper every call is sent and read through.</summary>
    private readonly PluginHttp _pluginHttp;

    /// <summary>The bot token.</summary>
    private readonly TelegramClientOptions _options;

    /// <summary>The clock a <c>Retry-After</c> date is compared with.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="TelegramApiClient"/> class.</summary>
    /// <param name="http">HTTP client every call is sent on.</param>
    /// <param name="pluginHttp">The SDK helper every call is sent and read through.</param>
    /// <param name="options">The bot token.</param>
    /// <param name="time">The clock a <c>Retry-After</c> date is compared with.</param>
    public TelegramApiClient(HttpClient http, PluginHttp pluginHttp, TelegramClientOptions options, TimeProvider time)
    {
        _http = http;
        _pluginHttp = pluginHttp;
        _options = options;
        _time = time;
    }

    /// <inheritdoc/>
    public async Task<SentMessage> SendMessageAsync(string chatId, string text, CancellationToken ct)
    {
        var address = TelegramEndpoint.Method(_options.BotToken, TelegramEndpoint.SendMessage);
        using var request = new HttpRequestMessage(HttpMethod.Post, address) { Content = SendMessageBody(chatId, text) };
        var answer = await SendAsync<TelegramMessageWire>(request, address, SendOperation, ct);
        if (answer.MessageId is not { } messageId)
        {
            throw new TelegramApiException(SendOperation, TelegramFailureKind.UnreadableAnswer, (int)HttpStatusCode.OK);
        }

        return new SentMessage(messageId);
    }

    /// <inheritdoc/>
    public async Task<BotIdentity> GetMeAsync(CancellationToken ct)
    {
        var address = TelegramEndpoint.Method(_options.BotToken, TelegramEndpoint.GetMe);
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        var user = await SendAsync<TelegramUserWire>(request, address, GetMeOperation, ct);
        if (user.Id is not { } id)
        {
            throw new TelegramApiException(GetMeOperation, TelegramFailureKind.UnreadableAnswer, (int)HttpStatusCode.OK);
        }

        return new BotIdentity(id, user.Username, user.IsBot ?? false);
    }

    /// <summary>
    /// Builds the JSON body of <c>sendMessage</c>: the chat, the text with no <c>parse_mode</c> (so nothing in it is read as
    /// markup), and link previews turned off, so Telegram never fetches the admin panel address in the message.
    /// </summary>
    /// <param name="chatId">The chat id; a numeric one is written as a JSON number, an <c>@username</c> as a string.</param>
    /// <param name="text">The cleaned message text.</param>
    /// <returns>The body.</returns>
    private static ByteArrayContent SendMessageBody(string chatId, string text)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            if (long.TryParse(chatId, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var numeric))
            {
                writer.WriteNumber("chat_id", numeric);
            }
            else
            {
                writer.WriteString("chat_id", chatId);
            }

            writer.WriteString("text", text);
            writer.WriteStartObject("link_preview_options");
            writer.WriteBoolean("is_disabled", true);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        var content = new ByteArrayContent(buffer.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue(JsonMediaType) { CharSet = "utf-8" };
        return content;
    }

    /// <summary>Parses an answer envelope.</summary>
    /// <typeparam name="T">The wire type of the result.</typeparam>
    /// <param name="answer">The answer body.</param>
    /// <returns>The envelope, or <see langword="null"/> when the body is not one.</returns>
    private static TelegramResponseWire<T>? Envelope<T>(byte[] answer)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<TelegramResponseWire<T>>(answer);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Tells why a failure status failed.</summary>
    /// <param name="status">The HTTP status, not a success.</param>
    /// <returns>The kind of failure.</returns>
    private static TelegramFailureKind KindOf(HttpStatusCode status)
    {
        return status switch
        {
            HttpStatusCode.TooManyRequests => TelegramFailureKind.RateLimited,
            >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => TelegramFailureKind.Refused,
            _ => TelegramFailureKind.Uncertain,
        };
    }

    /// <summary>Sends a request and reads the result of a success answer.</summary>
    /// <typeparam name="T">The wire type of the result.</typeparam>
    /// <param name="request">The request.</param>
    /// <param name="address">The address the request was built for.</param>
    /// <param name="operation">The operation, for a failure.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    /// <exception cref="TelegramApiException">The call failed; see <see cref="TelegramFailureKind"/>.</exception>
    private async Task<T> SendAsync<T>(HttpRequestMessage request, Uri address, string operation, CancellationToken ct)
        where T : class
    {
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));

        HttpStatusCode status;
        byte[] answer;
        TimeSpan? headerRetryAfter;
        try
        {
            using var response = await _pluginHttp.SendAsync(_http, request, TelegramEndpoint.Timeout, ct);
            PluginHttp.EnsureFinalHost(response, address);
            answer = await _pluginHttp.ReadBoundedAsync(response, TelegramEndpoint.MaxAnswerBytes, TelegramEndpoint.Timeout, ct);
            status = response.StatusCode;
            headerRetryAfter = RetryAfterOf(response);
        }
        catch (PluginHttpException)
        {
            // A timeout, a dropped connection or an answer too large: Telegram may have processed the request.
            throw new TelegramApiException(operation, TelegramFailureKind.Uncertain);
        }

        var envelope = Envelope<T>(answer);
        if ((int)status is >= 200 and < 300)
        {
            if (envelope is { Ok: true, Result: { } result })
            {
                return result;
            }

            throw new TelegramApiException(operation, TelegramFailureKind.UnreadableAnswer, (int)status, envelope?.ErrorCode);
        }

        var retryAfter = envelope?.Parameters?.RetryAfter is { } seconds and >= 0
            ? TimeSpan.FromSeconds(seconds)
            : headerRetryAfter;
        throw new TelegramApiException(
            operation,
            KindOf(status),
            (int)status,
            envelope?.ErrorCode,
            retryAfter,
            chatMigrated: envelope?.Parameters?.MigrateToChatId is not null);
    }

    /// <summary>Reads the wait Telegram asked for in a <c>Retry-After</c> header.</summary>
    /// <param name="response">The answer.</param>
    /// <returns>The wait, or <see langword="null"/> when the header is missing.</returns>
    private TimeSpan? RetryAfterOf(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header?.Delta is { } delta)
        {
            return delta;
        }

        if (header?.Date is { } date)
        {
            var wait = date - _time.GetUtcNow();
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }
}
