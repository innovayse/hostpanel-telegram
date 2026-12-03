using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Telegram.Application;

/// <summary>
/// The admin's connection test: sends one real test message, to the chat in the request body
/// (<c>{"chatId":"-1001234567890"}</c>) or, when the body names none, to the first operator chat. The answer shows the
/// chat id masked and never the token or a Telegram response body.
/// </summary>
public sealed class TelegramTestMessageEndpoint
{
    /// <summary>The JSON member that names the chat.</summary>
    private const string ChatIdMember = "chatId";

    /// <summary>Sends the message.</summary>
    private readonly TelegramNotifier _notifier;

    /// <summary>The chat used when the request names none, or <see langword="null"/> when there is none.</summary>
    private readonly string? _defaultChatId;

    /// <summary>Initializes a new instance of the <see cref="TelegramTestMessageEndpoint"/> class.</summary>
    /// <param name="notifier">Sends the message.</param>
    /// <param name="defaultChatId">The chat used when the request names none.</param>
    public TelegramTestMessageEndpoint(TelegramNotifier notifier, string? defaultChatId)
    {
        ArgumentNullException.ThrowIfNull(notifier);
        _notifier = notifier;
        _defaultChatId = defaultChatId;
    }

    /// <summary>Handles one test request.</summary>
    /// <param name="call">The admin call; its body is empty or a JSON object.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// A JSON reply with the message id when Telegram accepted the message; otherwise a problem: <c>invalid_body</c> or
    /// <c>invalid_chat</c> (400), <c>telegram_rate_limited</c> (503) or <c>telegram_refused</c> (502).
    /// </returns>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);

        string? chatId;
        try
        {
            chatId = ChatIdOf(call.Body) ?? _defaultChatId;
        }
        catch (JsonException)
        {
            return PluginReply.Problem((int)HttpStatusCode.BadRequest, "invalid_body", "The body is not a JSON object.");
        }

        if (chatId is null || !ChatIds.IsChatId(chatId))
        {
            return PluginReply.Problem(
                (int)HttpStatusCode.BadRequest, "invalid_chat", "Give a chat id such as -1001234567890 or a public @username.");
        }

        try
        {
            var sent = await _notifier.SendTestAsync(chatId, ct);
            return PluginReply.Json(new { sent = true, messageId = sent.MessageId, chat = ChatIds.Mask(chatId) });
        }
        catch (TelegramApiException ex) when (ex.Kind == TelegramFailureKind.RateLimited)
        {
            return PluginReply.Problem((int)HttpStatusCode.ServiceUnavailable, "telegram_rate_limited", ex.Message);
        }
        catch (TelegramApiException ex)
        {
            return PluginReply.Problem((int)HttpStatusCode.BadGateway, "telegram_refused", ex.Message);
        }
    }

    /// <summary>Reads the chat id a request body names.</summary>
    /// <param name="body">The body; empty names none.</param>
    /// <returns>The chat id text, or <see langword="null"/> when the body names none.</returns>
    /// <exception cref="JsonException">The body is not a JSON object, or its <c>chatId</c> is neither text nor an integer.</exception>
    private static string? ChatIdOf(ReadOnlyMemory<byte> body)
    {
        if (body.IsEmpty)
        {
            return null;
        }

        using var document = JsonDocument.Parse(body);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The body is not an object.");
        }

        if (!document.RootElement.TryGetProperty(ChatIdMember, out var chatId) || chatId.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return chatId.ValueKind switch
        {
            JsonValueKind.String => chatId.GetString(),
            JsonValueKind.Number when chatId.TryGetInt64(out var numeric) => numeric.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => throw new JsonException("The chat id is neither text nor an integer."),
        };
    }
}
