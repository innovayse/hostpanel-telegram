using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;

/// <summary>
/// Reads and checks the plugin settings. A setting that is missing or malformed is an
/// <see cref="InvalidOperationException"/> whose message names the setting and never its value.
/// </summary>
public sealed class TelegramSettingsReader
{
    /// <summary>The plugin id, the middle segment of every key.</summary>
    private const string PluginId = "telegram";

    /// <summary>The configuration the host gave the plugin.</summary>
    private readonly IConfiguration _configuration;

    /// <summary>Initializes a new instance of the <see cref="TelegramSettingsReader"/> class.</summary>
    /// <param name="configuration">The configuration the host gave the plugin.</param>
    public TelegramSettingsReader(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _configuration = configuration;
    }

    /// <summary>Reads how the plugin reaches the Bot API.</summary>
    /// <returns>The client options.</returns>
    /// <exception cref="InvalidOperationException">The bot token is missing or malformed.</exception>
    public TelegramClientOptions ReadClient()
    {
        var botToken = Read(TelegramConfigKeys.BotToken);
        if (botToken is null)
        {
            throw Invalid("The bot token is missing.");
        }

        if (!BotTokens.IsBotToken(botToken))
        {
            throw Invalid("The bot token is not the bot id, a colon and the secret, as BotFather gives it.");
        }

        return new TelegramClientOptions(botToken);
    }

    /// <summary>Reads the bot token alone, for the secrets a message must never carry; it may be malformed.</summary>
    /// <returns>The bot token, or <see langword="null"/> when it is not set.</returns>
    public string? ReadBotToken()
    {
        return Read(TelegramConfigKeys.BotToken);
    }

    /// <summary>Reads what the operator chose: the chats and the template.</summary>
    /// <returns>The notification options.</returns>
    /// <exception cref="InvalidOperationException">An operator chat id is malformed.</exception>
    public NotificationOptions ReadNotifications()
    {
        if (!ChatIds.TryParseList(Read(TelegramConfigKeys.OperatorChatIds), out var chatIds))
        {
            throw Invalid("An operator chat id is not a number such as -1001234567890 or a public @username.");
        }

        return new NotificationOptions(chatIds, ReadRaw(TelegramConfigKeys.OperatorTemplate));
    }

    /// <summary>Builds the failure of a setting.</summary>
    /// <param name="message">What is wrong, without the value.</param>
    /// <returns>The exception.</returns>
    private static InvalidOperationException Invalid(string message)
    {
        return new InvalidOperationException("Telegram: " + message);
    }

    /// <summary>Reads a setting, trimmed.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set or blank.</returns>
    private string? Read(string key)
    {
        var value = _configuration[$"integration:{PluginId}:{key}"];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Reads a setting as written, keeping its line breaks; a template may span lines.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when it is not set or blank.</returns>
    private string? ReadRaw(string key)
    {
        var value = _configuration[$"integration:{PluginId}:{key}"];
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
