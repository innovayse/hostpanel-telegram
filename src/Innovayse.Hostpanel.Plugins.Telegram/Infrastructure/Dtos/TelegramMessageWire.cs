using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Dtos;

/// <summary>The <c>Message</c> object <c>sendMessage</c> answers; only the message id is read.</summary>
internal sealed class TelegramMessageWire
{
    /// <summary>Gets or sets the message id, unique inside its chat.</summary>
    [JsonPropertyName("message_id")]
    public long? MessageId { get; set; }
}
