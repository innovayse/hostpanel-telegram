namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;

/// <summary>
/// A synthetic bot token and chat ids, and Bot API answers shaped as the Bot API reference describes them: the
/// <c>{"ok":true,"result":...}</c> envelope with a <c>Message</c> or <c>User</c> object, and the
/// <c>{"ok":false,"error_code":...,"description":...,"parameters":...}</c> envelope of a failure with the
/// <c>ResponseParameters</c> object. The descriptions are the texts the Bot API is known to answer. No value here belongs
/// to a real bot or chat.
/// </summary>
internal static class TelegramSamples
{
    /// <summary>A synthetic bot token: the bot id, a colon and a 36 character secret.</summary>
    public const string BotToken = "123456789:AAEtestTOKENsecretPART0123456789abcd";

    /// <summary>The secret part of <see cref="BotToken"/>, after the colon.</summary>
    public const string BotTokenSecret = "AAEtestTOKENsecretPART0123456789abcd";

    /// <summary>The first staff chat, a supergroup.</summary>
    public const string OperatorChat = "-1001234567890";

    /// <summary>The second staff chat, a public channel by username.</summary>
    public const string SecondOperatorChat = "@hostpanel_ops";

    /// <summary>The admin panel address of the invoice the sample messages are about.</summary>
    public const string InvoiceAdminUrl = "https://panel.example.com/admin/invoices/1042";

    /// <summary>The path of <c>sendMessage</c> for the sample token; it holds the token.</summary>
    public const string SendMessagePath = "/bot" + BotToken + "/sendMessage";

    /// <summary>The path of <c>getMe</c> for the sample token; it holds the token.</summary>
    public const string GetMePath = "/bot" + BotToken + "/getMe";

    /// <summary>The 200 answer to <c>sendMessage</c>: the envelope with the posted <c>Message</c>.</summary>
    public const string MessageSent = """
        {
          "ok": true,
          "result": {
            "message_id": 42,
            "from": { "id": 123456789, "is_bot": true, "first_name": "Hostpanel", "username": "hostpanel_alerts_bot" },
            "chat": { "id": -1001234567890, "title": "Ops", "type": "supergroup" },
            "date": 1764590400,
            "text": "Invoice INV-1042 was paid."
          }
        }
        """;

    /// <summary>The 200 answer to <c>getMe</c>: the envelope with the bot's <c>User</c>.</summary>
    public const string Me = """
        {
          "ok": true,
          "result": {
            "id": 123456789,
            "is_bot": true,
            "first_name": "Hostpanel",
            "username": "hostpanel_alerts_bot",
            "can_join_groups": true,
            "can_read_all_group_messages": false,
            "supports_inline_queries": false
          }
        }
        """;

    /// <summary>A 200 answer to <c>getMe</c> for an account that is not a bot.</summary>
    public const string MeNotABot = """
        {
          "ok": true,
          "result": { "id": 123456789, "is_bot": false, "first_name": "Someone" }
        }
        """;

    /// <summary>The 429 answer of flood control, with <c>retry_after</c> in seconds.</summary>
    /// <param name="seconds">The seconds Telegram asks to wait.</param>
    /// <returns>The body.</returns>
    public static string TooManyRequests(int seconds)
    {
        return $$"""
            {
              "ok": false,
              "error_code": 429,
              "description": "Too Many Requests: retry after {{seconds}}",
              "parameters": { "retry_after": {{seconds}} }
            }
            """;
    }

    /// <summary>The 400 answer for a chat that does not exist or the bot cannot see.</summary>
    public const string ChatNotFound = """
        {
          "ok": false,
          "error_code": 400,
          "description": "Bad Request: chat not found"
        }
        """;

    /// <summary>The 400 answer for a group that was upgraded to a supergroup, with the new chat id.</summary>
    public const string ChatMigrated = """
        {
          "ok": false,
          "error_code": 400,
          "description": "Bad Request: group chat was upgraded to a supergroup chat",
          "parameters": { "migrate_to_chat_id": -1009876543210 }
        }
        """;

    /// <summary>The 401 answer for a wrong or revoked token.</summary>
    public const string Unauthorized = """
        {
          "ok": false,
          "error_code": 401,
          "description": "Unauthorized"
        }
        """;

    /// <summary>The 403 answer for a bot that was removed from the chat.</summary>
    public const string BotKicked = """
        {
          "ok": false,
          "error_code": 403,
          "description": "Forbidden: bot was kicked from the supergroup chat"
        }
        """;

    /// <summary>The 500 answer of an internal error.</summary>
    public const string InternalError = """
        {
          "ok": false,
          "error_code": 500,
          "description": "Internal Server Error"
        }
        """;
}
