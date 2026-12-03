using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>The reason codes the host shows to staff.</summary>
public sealed class FailureReasonsTests
{
    /// <summary>Every failure kind has a code the SDK accepts, and a refusal names only Telegram's numeric error code.</summary>
    [Fact]
    public void Of_EveryKind_IsAValidReason()
    {
        foreach (var kind in Enum.GetValues<TelegramFailureKind>())
        {
            var reason = FailureReasons.Of(new TelegramApiException("send message", kind, 400, 400));

            Assert.True(NotificationDeliveryResult.IsValidReason(reason), reason);
        }

        Assert.Equal("telegram_403", FailureReasons.Of(new TelegramApiException("send message", TelegramFailureKind.Refused, 403, 403)));
        Assert.Equal(FailureReasons.Refused, FailureReasons.Of(new TelegramApiException("send message", TelegramFailureKind.Refused, 400)));
        Assert.Equal(
            FailureReasons.ChatMigrated,
            FailureReasons.Of(new TelegramApiException("send message", TelegramFailureKind.Refused, 400, 400, chatMigrated: true)));
    }

    /// <summary>Every fixed code is valid.</summary>
    [Fact]
    public void FixedCodes_AreValidReasons()
    {
        string[] codes =
        [
            FailureReasons.RateLimited,
            FailureReasons.ChatMigrated,
            FailureReasons.OutcomeUnknown,
            FailureReasons.UnreadableAnswer,
            FailureReasons.Refused,
            FailureReasons.DeliveryInProgress,
            FailureReasons.NotConfigured,
            FailureReasons.StoreUnavailable,
            DeliveryPlan.NoRecipient,
            DeliveryPlan.AudienceNotSupported,
        ];

        Assert.All(codes, code => Assert.True(NotificationDeliveryResult.IsValidReason(code), code));
    }
}
