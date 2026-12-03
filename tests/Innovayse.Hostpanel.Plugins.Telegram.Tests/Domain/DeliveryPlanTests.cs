using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>Who a message goes to.</summary>
public sealed class DeliveryPlanTests
{
    /// <summary>The options of an operator with two chats.</summary>
    private static readonly NotificationOptions TwoChats =
        new([TelegramSamples.OperatorChat, TelegramSamples.SecondOperatorChat], null);

    /// <summary>Builds a message.</summary>
    /// <param name="audience">The audience.</param>
    /// <param name="recipient">The client's address, or <see langword="null"/>.</param>
    /// <returns>The message.</returns>
    private static NotificationMessage Message(NotificationAudience audience, NotificationRecipient? recipient = null)
    {
        return NotificationMessage.Create(
            "evt-1", NotificationEventKinds.InvoicePaid, audience, "en", "Invoice paid.", "INV-1", null, null, recipient, DateTimeOffset.UnixEpoch);
    }

    /// <summary>A staff message goes to every operator chat.</summary>
    [Fact]
    public void Of_StaffMessage_GoesToEveryOperatorChat()
    {
        var plan = DeliveryPlan.Of(Message(NotificationAudience.Staff), TwoChats);

        Assert.Equal(new[] { TelegramSamples.OperatorChat, TelegramSamples.SecondOperatorChat }, plan.ChatIds);
        Assert.Null(plan.SkipReason);
    }

    /// <summary>A staff message with no operator chat is skipped.</summary>
    [Fact]
    public void Of_StaffMessageWithoutChats_IsSkipped()
    {
        var plan = DeliveryPlan.Of(Message(NotificationAudience.Staff), new NotificationOptions([], null));

        Assert.Empty(plan.ChatIds);
        Assert.Equal(DeliveryPlan.NoRecipient, plan.SkipReason);
    }

    /// <summary>A client message is never sent, whatever address the host gives.</summary>
    [Fact]
    public void Of_ClientMessage_IsSkippedAsUnsupported()
    {
        var phone = NotificationRecipient.Create(NotificationRecipientKind.Phone, "+15005550009");
        var email = NotificationRecipient.Create(NotificationRecipientKind.Email, "client@example.com");

        Assert.Equal(DeliveryPlan.AudienceNotSupported, DeliveryPlan.Of(Message(NotificationAudience.Client), TwoChats).SkipReason);
        Assert.Equal(DeliveryPlan.AudienceNotSupported, DeliveryPlan.Of(Message(NotificationAudience.Client, phone), TwoChats).SkipReason);
        Assert.Equal(DeliveryPlan.AudienceNotSupported, DeliveryPlan.Of(Message(NotificationAudience.Client, email), TwoChats).SkipReason);
    }
}
