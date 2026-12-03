using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Dtos;

/// <summary>The <c>User</c> object <c>getMe</c> answers for the bot itself.</summary>
internal sealed class TelegramUserWire
{
    /// <summary>Gets or sets the bot's user id.</summary>
    [JsonPropertyName("id")]
    public long? Id { get; set; }

    /// <summary>Gets or sets a value indicating whether the user is a bot.</summary>
    [JsonPropertyName("is_bot")]
    public bool? IsBot { get; set; }

    /// <summary>Gets or sets the bot's username, without the <c>@</c>.</summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }
}
