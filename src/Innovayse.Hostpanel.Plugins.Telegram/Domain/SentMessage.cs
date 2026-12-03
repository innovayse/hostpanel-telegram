namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>A message Telegram accepted.</summary>
/// <param name="MessageId">The <c>message_id</c> Telegram gave the message; unique only inside its chat.</param>
public sealed record SentMessage(long MessageId);
