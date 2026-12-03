using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Dtos;

/// <summary>The <c>ResponseParameters</c> object of a failed Bot API request.</summary>
internal sealed class TelegramResponseParametersWire
{
    /// <summary>Gets or sets the seconds to wait before the request can be repeated, when flood control was exceeded.</summary>
    [JsonPropertyName("retry_after")]
    public int? RetryAfter { get; set; }

    /// <summary>Gets or sets the new id of a group that was migrated to a supergroup.</summary>
    [JsonPropertyName("migrate_to_chat_id")]
    public long? MigrateToChatId { get; set; }
}
