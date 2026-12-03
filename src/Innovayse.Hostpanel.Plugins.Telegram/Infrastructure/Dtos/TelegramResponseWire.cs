using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Dtos;

/// <summary>
/// The envelope of every Bot API answer: <c>ok</c>, then <c>result</c> on success, or <c>error_code</c> and
/// <c>parameters</c> on failure. Telegram's human readable <c>description</c> is deliberately not read, so it can never
/// reach a log line or an answer.
/// </summary>
/// <typeparam name="T">The wire type of <c>result</c>.</typeparam>
internal sealed class TelegramResponseWire<T>
    where T : class
{
    /// <summary>Gets or sets a value indicating whether the request succeeded.</summary>
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    /// <summary>Gets or sets the result of a successful request.</summary>
    [JsonPropertyName("result")]
    public T? Result { get; set; }

    /// <summary>Gets or sets Telegram's numeric error code of a failed request.</summary>
    [JsonPropertyName("error_code")]
    public int? ErrorCode { get; set; }

    /// <summary>Gets or sets what Telegram says about how to handle the failure.</summary>
    [JsonPropertyName("parameters")]
    public TelegramResponseParametersWire? Parameters { get; set; }
}
