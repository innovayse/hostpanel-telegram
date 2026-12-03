using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Telegram.Application.Interfaces;

/// <summary>The calls the plugin makes to the Telegram Bot API, authenticated by the bot token in the address.</summary>
public interface ITelegramApi
{
    /// <summary>Posts one plain text message to a chat, with link previews off.</summary>
    /// <param name="chatId">The chat id (see <see cref="ChatIds"/>).</param>
    /// <param name="text">The message text, already cleaned (see <see cref="MessageSafety"/>).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The message Telegram accepted.</returns>
    /// <exception cref="TelegramApiException">Telegram refused the message, asked to slow down, or could not be reached.</exception>
    Task<SentMessage> SendMessageAsync(string chatId, string text, CancellationToken ct);

    /// <summary>Reads the bot the token belongs to (<c>getMe</c>), without sending anything.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The bot.</returns>
    /// <exception cref="TelegramApiException">Telegram refused the token or could not be reached.</exception>
    Task<BotIdentity> GetMeAsync(CancellationToken ct);
}
