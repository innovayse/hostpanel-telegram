namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>
/// What the operator chose, read from the plugin settings. It holds no credential. Which events reach the channel is
/// decided in the host's admin panel, not here.
/// </summary>
/// <param name="OperatorChatIds">The operator chats (see <see cref="ChatIds"/>); every staff message goes to each.</param>
/// <param name="OperatorTemplate">The template of a staff message; blank uses the default.</param>
public sealed record NotificationOptions(IReadOnlyList<string> OperatorChatIds, string? OperatorTemplate);
