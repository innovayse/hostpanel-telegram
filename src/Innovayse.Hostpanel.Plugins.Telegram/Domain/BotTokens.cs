namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>
/// The shape of a bot token from BotFather: the bot's numeric id, a colon, and a secret of letters, digits, <c>_</c> and
/// <c>-</c>. The token is placed in the path of every Bot API address, so only this shape is ever accepted: a value with a
/// slash, a dot, a <c>?</c> or a <c>%</c> could otherwise change which address is called.
/// </summary>
public static class BotTokens
{
    /// <summary>The fewest digits of the bot id part.</summary>
    private const int MinIdDigits = 1;

    /// <summary>The most digits of the bot id part; a 64-bit integer has at most 19.</summary>
    private const int MaxIdDigits = 19;

    /// <summary>The shortest secret part accepted. Tokens issued today carry 35 characters.</summary>
    private const int MinSecretLength = 30;

    /// <summary>The longest secret part accepted, leaving room for a longer token format.</summary>
    private const int MaxSecretLength = 64;

    /// <summary>Tells whether a value has the shape of a bot token.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for <c>&lt;digits&gt;:&lt;secret&gt;</c>.</returns>
    public static bool IsBotToken(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var colon = value.IndexOf(':', StringComparison.Ordinal);
        if (colon is < MinIdDigits or > MaxIdDigits)
        {
            return false;
        }

        var id = value.AsSpan(0, colon);
        var secret = value.AsSpan(colon + 1);
        if (id[0] == '0' || id.IndexOfAnyExceptInRange('0', '9') >= 0)
        {
            return false;
        }

        if (secret.Length is < MinSecretLength or > MaxSecretLength)
        {
            return false;
        }

        foreach (var character in secret)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
