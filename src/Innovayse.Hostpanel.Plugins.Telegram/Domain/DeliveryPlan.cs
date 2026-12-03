using Hostpanel.Sdk.Plugins.Notifications;

namespace Innovayse.Hostpanel.Plugins.Telegram.Domain;

/// <summary>
/// Who one message goes to: every operator chat for a staff message, or nothing, with the reason the channel sends
/// nothing. A client message is never sent: the host's recipient is a phone number or an e-mail address, and a bot can
/// only write to a chat id of someone who started a conversation with it.
/// </summary>
/// <param name="ChatIds">The chat ids to send to; empty when <paramref name="SkipReason"/> is set.</param>
/// <param name="SkipReason">The reason nothing is sent, or <see langword="null"/> when there are chats.</param>
public sealed record DeliveryPlan(IReadOnlyList<string> ChatIds, string? SkipReason)
{
    /// <summary>The reason of a message for an audience the channel does not serve.</summary>
    public const string AudienceNotSupported = "audience_not_supported";

    /// <summary>The reason of a message that has nobody to go to.</summary>
    public const string NoRecipient = "no_recipient";

    /// <summary>Decides who a message goes to.</summary>
    /// <param name="message">The message the host asked the channel to send.</param>
    /// <param name="options">What the operator configured.</param>
    /// <returns>The plan.</returns>
    public static DeliveryPlan Of(NotificationMessage message, NotificationOptions options)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(options);

        if (message.Audience != NotificationAudience.Staff)
        {
            return Skip(AudienceNotSupported);
        }

        return options.OperatorChatIds.Count == 0 ? Skip(NoRecipient) : new DeliveryPlan(options.OperatorChatIds, null);
    }

    /// <summary>Builds a plan that sends nothing.</summary>
    /// <param name="reason">Why nothing is sent.</param>
    /// <returns>The plan.</returns>
    private static DeliveryPlan Skip(string reason)
    {
        return new DeliveryPlan([], reason);
    }
}
