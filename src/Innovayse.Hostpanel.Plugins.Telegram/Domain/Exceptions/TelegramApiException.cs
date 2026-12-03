using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;

/// <summary>
/// A call to the Bot API that did not succeed. The message is built from fixed words, the HTTP status and Telegram's
/// numeric <c>error_code</c> only: it never holds the bot token, the request address (which carries the token), a chat id,
/// a message text or Telegram's <c>description</c>.
/// </summary>
public sealed class TelegramApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="TelegramApiException"/> class.</summary>
    /// <param name="operation">The operation that failed, a fixed word such as <c>send message</c>.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status Telegram answered, or <see langword="null"/> when there was no answer.</param>
    /// <param name="errorCode">Telegram's <c>error_code</c>, or <see langword="null"/> when it gave none.</param>
    /// <param name="retryAfter">How long Telegram asked to wait before the next request, or <see langword="null"/>.</param>
    /// <param name="chatMigrated">Whether Telegram answered that the group became a supergroup with a new chat id.</param>
    public TelegramApiException(
        string operation,
        TelegramFailureKind kind,
        int? httpStatus = null,
        int? errorCode = null,
        TimeSpan? retryAfter = null,
        bool chatMigrated = false)
        : base(Describe(operation, kind, httpStatus, errorCode))
    {
        Operation = operation;
        Kind = kind;
        HttpStatus = httpStatus;
        ErrorCode = errorCode;
        RetryAfter = retryAfter;
        ChatMigrated = chatMigrated;
    }

    /// <summary>Gets the operation that failed.</summary>
    public string Operation { get; }

    /// <summary>Gets why the call failed.</summary>
    public TelegramFailureKind Kind { get; }

    /// <summary>Gets the HTTP status Telegram answered, or <see langword="null"/> when there was no answer.</summary>
    public int? HttpStatus { get; }

    /// <summary>Gets Telegram's <c>error_code</c>, or <see langword="null"/> when it gave none.</summary>
    public int? ErrorCode { get; }

    /// <summary>Gets how long Telegram asked to wait before the next request, or <see langword="null"/>.</summary>
    public TimeSpan? RetryAfter { get; }

    /// <summary>
    /// Gets a value indicating whether Telegram answered with <c>migrate_to_chat_id</c>: the group was upgraded to a
    /// supergroup and the operator must enter the new chat id.
    /// </summary>
    public bool ChatMigrated { get; }

    /// <summary>Gets a value indicating whether sending the same request again later cannot post a message twice.</summary>
    public bool IsRetryable => Kind == TelegramFailureKind.RateLimited;

    /// <summary>Builds the fixed message of a failure.</summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="kind">Why it failed.</param>
    /// <param name="httpStatus">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="errorCode">Telegram's error code, or <see langword="null"/>.</param>
    /// <returns>The message.</returns>
    private static string Describe(string operation, TelegramFailureKind kind, int? httpStatus, int? errorCode)
    {
        var status = httpStatus is null ? "no answer" : $"HTTP {httpStatus}";
        var code = errorCode is null ? string.Empty : $", Telegram error {errorCode}";
        return $"Telegram {operation} failed ({kind}, {status}{code}).";
    }
}
