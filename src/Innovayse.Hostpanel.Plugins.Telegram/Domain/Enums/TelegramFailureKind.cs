namespace Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;

/// <summary>Why a call to the Bot API failed. Values start at 1; 0 is not a failure.</summary>
public enum TelegramFailureKind
{
    /// <summary>
    /// Telegram answered 429 (flood control): the request was not processed and may be sent again after the
    /// <c>retry_after</c> seconds it named.
    /// </summary>
    RateLimited = 1,

    /// <summary>
    /// Telegram refused the request (a 4xx other than 429), for example a wrong token (401), a bot that was blocked or
    /// removed from the chat (403) or a chat that does not exist (400).
    /// </summary>
    Refused = 2,

    /// <summary>
    /// The outcome is unknown: a 5xx, a timeout or a dropped connection. Telegram may have posted the message, so sending
    /// again could post it twice.
    /// </summary>
    Uncertain = 3,

    /// <summary>Telegram answered success, but the body could not be read as the expected document.</summary>
    UnreadableAnswer = 4,
}
