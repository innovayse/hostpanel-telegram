namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;

/// <summary>The keys of the settings declared in <c>plugin.json</c>, read as <c>integration:telegram:{key}</c>.</summary>
public static class TelegramConfigKeys
{
    /// <summary>The bot token from BotFather, a secret setting.</summary>
    public const string BotToken = "bot_token";

    /// <summary>The operator chat ids, separated by commas; every staff message goes to each.</summary>
    public const string OperatorChatIds = "operator_chat_ids";

    /// <summary>The template of a staff message.</summary>
    public const string OperatorTemplate = "operator_template";

    /// <summary>Gets every key the code reads.</summary>
    public static IReadOnlyList<string> All { get; } = [BotToken, OperatorChatIds, OperatorTemplate];
}
