using System.Globalization;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>
/// The short machine codes the plugin gives for a message that was not delivered. A code is lower case ASCII, at most 64
/// characters, and never holds Telegram's text, the bot token or a chat id: a refusal names only Telegram's numeric
/// error code.
/// </summary>
public static class FailureReasons
{
    /// <summary>Telegram answered 429.</summary>
    public const string RateLimited = "rate_limited";

    /// <summary>Telegram may have posted the message but the answer is lost or unreadable.</summary>
    public const string OutcomeUnknown = "outcome_unknown";

    /// <summary>Telegram answered success with a body that is not a message.</summary>
    public const string UnreadableAnswer = "unreadable_answer";

    /// <summary>Telegram refused the message and gave no error code.</summary>
    public const string Refused = "refused";

    /// <summary>The group became a supergroup with a new chat id; the operator must enter it.</summary>
    public const string ChatMigrated = "chat_migrated";

    /// <summary>Another delivery of the same message is sending to the chat now.</summary>
    public const string DeliveryInProgress = "delivery_in_progress";

    /// <summary>A setting is missing or malformed.</summary>
    public const string NotConfigured = "not_configured";

    /// <summary>The plugin store could not be read or written before anything was sent.</summary>
    public const string StoreUnavailable = "store_unavailable";

    /// <summary>The prefix of a refusal that names Telegram's numeric error code.</summary>
    private const string RefusalPrefix = "telegram_";

    /// <summary>Gives the code of a failed call to the Bot API.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The code, for example <c>rate_limited</c> or <c>telegram_403</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The failure kind is not a defined one.</exception>
    public static string Of(TelegramApiException failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return failure.Kind switch
        {
            TelegramFailureKind.RateLimited => RateLimited,
            TelegramFailureKind.Uncertain => OutcomeUnknown,
            TelegramFailureKind.UnreadableAnswer => UnreadableAnswer,
            TelegramFailureKind.Refused when failure.ChatMigrated => ChatMigrated,
            TelegramFailureKind.Refused => failure.ErrorCode is { } code
                ? RefusalPrefix + code.ToString(CultureInfo.InvariantCulture)
                : Refused,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure.Kind, "Unknown failure kind."),
        };
    }
}
