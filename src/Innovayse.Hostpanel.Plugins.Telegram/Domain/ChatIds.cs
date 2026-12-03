using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>
/// The chat ids the plugin sends to. The Bot API takes the target chat as an integer (a user, a group, or a supergroup
/// or channel, whose ids start with <c>-100</c>) or as <c>@username</c> of a public channel or supergroup.
/// </summary>
public static class ChatIds
{
    /// <summary>The shortest public username Telegram allows, without the <c>@</c>.</summary>
    private const int MinUsernameLength = 5;

    /// <summary>The longest public username Telegram allows, without the <c>@</c>.</summary>
    private const int MaxUsernameLength = 32;

    /// <summary>
    /// The largest absolute chat id the plugin accepts. The Bot API documents that an id fits in a signed 64-bit integer
    /// and has at most 52 significant bits; a supergroup id such as <c>-1001234567890</c> is far below this.
    /// </summary>
    private const long MaxAbsoluteId = (1L << 53) - 1;

    /// <summary>How many characters of a chat id a masked one keeps at its end.</summary>
    private const int VisibleTail = 4;

    /// <summary>Tells whether a value is a chat id the plugin accepts.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a non-zero integer chat id or an <c>@username</c>.</returns>
    public static bool IsChatId(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (value[0] == '@')
        {
            return IsUsername(value.AsSpan(1));
        }

        return IsNumeric(value);
    }

    /// <summary>Parses a list of chat ids separated by commas, spaces or line breaks; duplicates are kept once.</summary>
    /// <param name="text">The setting text; blank is an empty list.</param>
    /// <param name="chatIds">The chat ids in the order given, or empty when the text is malformed.</param>
    /// <returns><see langword="true"/> when every entry is a chat id.</returns>
    public static bool TryParseList(string? text, out IReadOnlyList<string> chatIds)
    {
        chatIds = [];
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var parsed = new List<string>();
        foreach (var entry in text.Split([',', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!IsChatId(entry))
            {
                return false;
            }

            if (!parsed.Contains(entry, StringComparer.OrdinalIgnoreCase))
            {
                parsed.Add(entry);
            }
        }

        chatIds = parsed;
        return true;
    }

    /// <summary>Masks a chat id for an answer, keeping only its last characters.</summary>
    /// <param name="chatId">The chat id.</param>
    /// <returns>The masked id, for example <c>***7890</c>.</returns>
    public static string Mask(string chatId)
    {
        ArgumentNullException.ThrowIfNull(chatId);
        return chatId.Length <= VisibleTail ? "***" : "***" + chatId[^VisibleTail..];
    }

    /// <summary>Tells whether a value is a non-zero integer chat id within the documented range.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a numeric chat id.</returns>
    private static bool IsNumeric(string value)
    {
        var digits = value[0] == '-' ? value.AsSpan(1) : value.AsSpan();
        if (digits.Length == 0 || digits[0] == '0' || digits.IndexOfAnyExceptInRange('0', '9') >= 0)
        {
            return false;
        }

        return long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var id)
            && id is >= -MaxAbsoluteId and <= MaxAbsoluteId;
    }

    /// <summary>Tells whether a value is a public username: a letter, then letters, digits or underscores.</summary>
    /// <param name="name">The username without the <c>@</c>.</param>
    /// <returns><see langword="true"/> for a username.</returns>
    private static bool IsUsername(ReadOnlySpan<char> name)
    {
        if (name.Length is < MinUsernameLength or > MaxUsernameLength || !char.IsAsciiLetter(name[0]))
        {
            return false;
        }

        foreach (var character in name)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }
}
