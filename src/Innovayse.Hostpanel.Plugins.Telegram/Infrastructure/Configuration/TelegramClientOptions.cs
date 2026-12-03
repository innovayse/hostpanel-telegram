namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;

/// <summary>
/// How the plugin reaches the Bot API: the bot token. A class and not a record, so no generated <c>ToString</c> can ever
/// print the token.
/// </summary>
public sealed class TelegramClientOptions
{
    /// <summary>Initializes a new instance of the <see cref="TelegramClientOptions"/> class.</summary>
    /// <param name="botToken">The bot token, already checked by <see cref="Domain.BotTokens.IsBotToken"/>.</param>
    public TelegramClientOptions(string botToken)
    {
        BotToken = botToken;
    }

    /// <summary>Gets the bot token. Never logged, never returned, and part of every request address.</summary>
    public string BotToken { get; }
}
