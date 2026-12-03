namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;

/// <summary>
/// Where the Bot API lives and the limits of a call to it. A Bot API address carries the bot token in its path
/// (<c>https://api.telegram.org/bot&lt;token&gt;/&lt;method&gt;</c>), so an address built here is a secret: it is never
/// logged, never put in an exception and never returned.
/// </summary>
public static class TelegramEndpoint
{
    /// <summary>The only host the plugin calls.</summary>
    public static readonly Uri BaseAddress = new("https://api.telegram.org/");

    /// <summary>How long one call may take.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The largest answer read, in bytes.</summary>
    public const int MaxAnswerBytes = 64 * 1024;

    /// <summary>The Bot API method that posts a text message.</summary>
    public const string SendMessage = "sendMessage";

    /// <summary>The Bot API method that describes the bot a token belongs to.</summary>
    public const string GetMe = "getMe";

    /// <summary>Gives the address of a Bot API method.</summary>
    /// <param name="botToken">The bot token, already checked by <see cref="Domain.BotTokens.IsBotToken"/>.</param>
    /// <param name="method">The method name, one of the constants of this class.</param>
    /// <returns>The absolute address; a secret, since it holds the token.</returns>
    public static Uri Method(string botToken, string method)
    {
        // A leading slash keeps the "bot<id>:" segment a path: without it, "bot123456789:" reads as a URI scheme on Linux.
        return new Uri(BaseAddress, $"/bot{botToken}/{method}");
    }
}
