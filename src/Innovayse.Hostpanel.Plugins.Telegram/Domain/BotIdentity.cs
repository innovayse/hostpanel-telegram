namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>The bot a token belongs to, as <c>getMe</c> answers it. It holds no credential.</summary>
/// <param name="Id">The bot's user id.</param>
/// <param name="Username">The bot's username without the <c>@</c>, or <see langword="null"/> when Telegram gave none.</param>
/// <param name="IsBot">Whether Telegram reports the account as a bot.</param>
public sealed record BotIdentity(long Id, string? Username, bool IsBot);
