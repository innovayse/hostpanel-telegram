using System.Net;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Notifications;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Application;

/// <summary>
/// Delivering a message of the host through the plugin's <see cref="INotificationChannelPlugin"/> contract, against the
/// stub Telegram server: what is sent, what the host is answered, and that a redelivery never sends a duplicate.
/// </summary>
public sealed class TelegramDeliverTests
{
    /// <summary>The text of the sample staff message, as the host would write it.</summary>
    private const string PaidText = "Invoice INV-1042 was paid.";

    /// <summary>Builds a staff message about invoice INV-1042 with a link into the admin panel.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The message.</returns>
    private static NotificationMessage Staff(
        string eventId = "evt-1", string text = PaidText, string kind = NotificationEventKinds.InvoicePaid)
    {
        return NotificationMessage.Create(
            eventId, kind, NotificationAudience.Staff, "en", text, "INV-1042", new Uri(TelegramSamples.InvoiceAdminUrl), null, null, DateTimeOffset.UnixEpoch);
    }

    /// <summary>Builds a client message.</summary>
    /// <param name="recipient">The client's address, or <see langword="null"/> for none.</param>
    /// <returns>The message.</returns>
    private static NotificationMessage Client(NotificationRecipient? recipient)
    {
        return NotificationMessage.Create(
            "evt-client-1", NotificationEventKinds.InvoicePaid, NotificationAudience.Client, "en", "Your invoice INV-1042 was paid.", "INV-1042", null, null, recipient, DateTimeOffset.UnixEpoch);
    }

    /// <summary>Reads the JSON body of a request the plugin sent.</summary>
    /// <param name="request">The recorded request.</param>
    /// <returns>The parsed body.</returns>
    private static JsonElement BodyOf(RecordedRequest request)
    {
        using var document = JsonDocument.Parse(request.Body);
        return document.RootElement.Clone();
    }

    /// <summary>Reads the chat id of a request the plugin sent, as text.</summary>
    /// <param name="request">The recorded request.</param>
    /// <returns>The chat id.</returns>
    private static string ChatOf(RecordedRequest request)
    {
        var chat = BodyOf(request).GetProperty("chat_id");
        return chat.ValueKind == JsonValueKind.Number ? chat.GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture) : chat.GetString()!;
    }

    /// <summary>
    /// A staff message is posted once to the operator chat as plain text with the host's text and the admin link, with
    /// link previews off, and is delivered.
    /// </summary>
    [Fact]
    public async Task Deliver_StaffMessage_PostsTheTextAndTheLinkAndIsDelivered()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.True(result.IsWellFormed());
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal("api.telegram.org", request.Host);
        Assert.Equal(TelegramSamples.SendMessagePath, request.Path);
        Assert.StartsWith("application/json", request.Headers["Content-Type"], StringComparison.Ordinal);
        var body = BodyOf(request);
        Assert.Equal(JsonValueKind.Number, body.GetProperty("chat_id").ValueKind);
        Assert.Equal(TelegramSamples.OperatorChat, ChatOf(request));
        Assert.Equal(PaidText + "\n" + TelegramSamples.InvoiceAdminUrl, body.GetProperty("text").GetString());
        Assert.False(body.TryGetProperty("parse_mode", out _), "The text is sent without a parse mode, as plain text.");
        Assert.True(body.GetProperty("link_preview_options").GetProperty("is_disabled").GetBoolean());
    }

    /// <summary>A staff message goes to every operator chat, one request each; a username is sent as a string.</summary>
    [Fact]
    public async Task Deliver_TwoChats_SendsToEach()
    {
        var harness = new PluginHarness().With("operator_chat_ids", TelegramSamples.OperatorChat + ", " + TelegramSamples.SecondOperatorChat);
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.Equal(
            new[] { TelegramSamples.OperatorChat, TelegramSamples.SecondOperatorChat },
            harness.Server.Requests.Select(ChatOf));
        Assert.Equal(JsonValueKind.String, BodyOf(harness.Server.Requests[1]).GetProperty("chat_id").ValueKind);
    }

    /// <summary>The operator's template can use the record number, and an unknown kind is sent from the host's text.</summary>
    [Fact]
    public async Task Deliver_TemplateWithNumber_AndUnknownKind_SendsFromTheText()
    {
        var harness = new PluginHarness().With("operator_template", "{text} ({number}) {link}");
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var result = await harness.Plugin().DeliverAsync(Staff(text: "Something new happened.", kind: "billing.something_new"), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.Equal(
            "Something new happened. (INV-1042) " + TelegramSamples.InvoiceAdminUrl,
            BodyOf(Assert.Single(harness.Server.Requests)).GetProperty("text").GetString());
    }

    /// <summary>Markup characters in the text are sent as they are, never read as HTML or Markdown.</summary>
    [Fact]
    public async Task Deliver_TextWithMarkup_IsSentAsPlainText()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        const string text = "Ticket <b>#7</b> from *a&b* [x](https://evil.example)";

        await harness.Plugin().DeliverAsync(Staff(text: text), CancellationToken.None);

        var body = BodyOf(Assert.Single(harness.Server.Requests));
        Assert.StartsWith(text, body.GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.False(body.TryGetProperty("parse_mode", out _));
    }

    /// <summary>A redelivery of the same event id answers delivered and never posts a second message.</summary>
    [Fact]
    public async Task Deliver_RetriedEvent_DoesNotSendADuplicate()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        var plugin = harness.Plugin();

        var first = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var second = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Delivered, first.Outcome);
        Assert.Equal(NotificationDeliveryOutcome.Delivered, second.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
    }

    /// <summary>A retry after a partial failure sends only to the chat that was not sent, and ends delivered.</summary>
    [Fact]
    public async Task Deliver_RetryAfterPartialFailure_SendsOnlyTheMissingChat()
    {
        var harness = new PluginHarness().With("operator_chat_ids", TelegramSamples.OperatorChat + "," + TelegramSamples.SecondOperatorChat);
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, TelegramSamples.TooManyRequests(3600));
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        var plugin = harness.Plugin();

        var first = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var second = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, first.Outcome);
        Assert.Equal(TimeSpan.FromHours(1), first.RetryAfter);
        Assert.Equal(NotificationDeliveryOutcome.Delivered, second.Outcome);
        Assert.Equal(3, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
        Assert.Equal(TelegramSamples.SecondOperatorChat, ChatOf(harness.Server.Requests[2]));
    }

    /// <summary>A short <c>retry_after</c> is waited out inside the call, at least as long as Telegram asked, and the message is delivered.</summary>
    [Fact]
    public async Task Deliver_ShortRateLimit_BacksOffInTheCallAndDelivers()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, TelegramSamples.TooManyRequests(3));
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        var plugin = harness.Plugin();
        var started = harness.Time.GetUtcNow();

        var result = await harness.RunAsync(() => plugin.DeliverAsync(Staff(), CancellationToken.None));

        Assert.Equal(NotificationDeliveryOutcome.Delivered, result.Outcome);
        Assert.Equal(2, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
        Assert.True(harness.Time.GetUtcNow() - started >= TimeSpan.FromSeconds(3), "The retry must wait at least retry_after.");
    }

    /// <summary>A 429 with a long <c>retry_after</c> is not waited out: the host is asked to retry after that wait.</summary>
    [Fact]
    public async Task Deliver_RateLimitWithALongRetryAfter_AnswersRetryLaterWithTheDelay()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, TelegramSamples.TooManyRequests(120));

        var result = await harness.RunAsync(() => harness.Plugin().DeliverAsync(Staff(), CancellationToken.None));

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, result.Outcome);
        Assert.Equal(TimeSpan.FromMinutes(2), result.RetryAfter);
        Assert.Equal(FailureReasons.RateLimited, result.Reason);
        Assert.True(result.IsWellFormed());
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
    }

    /// <summary>A vendor error (chat not found) fails the message with Telegram's code, and a redelivery does not try again.</summary>
    [Fact]
    public async Task Deliver_VendorError_FailsWithTheErrorCodeAndIsNotRetried()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.BadRequest, TelegramSamples.ChatNotFound);
        var plugin = harness.Plugin();

        var first = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var second = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, first.Outcome);
        Assert.Equal("telegram_400", first.Reason);
        Assert.True(first.IsWellFormed());
        Assert.Equal(NotificationDeliveryOutcome.Failed, second.Outcome);
        Assert.Equal("telegram_400", second.Reason);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
        Assert.Contains(harness.Logger.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("400", StringComparison.Ordinal));
        Assert.DoesNotContain("chat not found", harness.Logger.AllText, StringComparison.Ordinal);
    }

    /// <summary>A bot removed from the chat fails with Telegram's 403.</summary>
    [Fact]
    public async Task Deliver_BotKicked_FailsWith403()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.Forbidden, TelegramSamples.BotKicked);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal("telegram_403", result.Reason);
    }

    /// <summary>A group upgraded to a supergroup fails with a reason that tells the operator to enter the new chat id.</summary>
    [Fact]
    public async Task Deliver_ChatMigrated_FailsWithChatMigrated()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.BadRequest, TelegramSamples.ChatMigrated);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal(FailureReasons.ChatMigrated, result.Reason);
    }

    /// <summary>A server error leaves the outcome unknown: the message fails and is never sent again.</summary>
    [Fact]
    public async Task Deliver_UncertainOutcome_FailsAndIsNotSentAgain()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.InternalServerError, TelegramSamples.InternalError);
        var plugin = harness.Plugin();

        var first = await plugin.DeliverAsync(Staff(), CancellationToken.None);
        var second = await plugin.DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, first.Outcome);
        Assert.Equal(FailureReasons.OutcomeUnknown, first.Reason);
        Assert.Equal(NotificationDeliveryOutcome.Failed, second.Outcome);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
    }

    /// <summary>A dropped connection after the request left is an unknown outcome, not a retry, never throws, and logs no address.</summary>
    [Fact]
    public async Task Deliver_DroppedConnection_FailsWithoutThrowingOrLoggingTheAddress()
    {
        var harness = new PluginHarness();
        harness.Server.Drop(HttpMethod.Post, TelegramSamples.SendMessagePath);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Failed, result.Outcome);
        Assert.Equal(FailureReasons.OutcomeUnknown, result.Reason);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain("api.telegram.org", harness.Logger.AllText, StringComparison.Ordinal);
    }

    /// <summary>A delivery that finds another delivery sending to the same chat sends nothing and asks for a retry.</summary>
    [Fact]
    public async Task Deliver_LockHeldByAnotherDelivery_AnswersRetryLater()
    {
        var harness = new PluginHarness();
        await harness.Store.SetAsync(DeliveryKeys.Lock("evt-1", TelegramSamples.OperatorChat), "1", CancellationToken.None);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, result.Outcome);
        Assert.Equal(FailureReasons.DeliveryInProgress, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A client message is skipped as unsupported, with or without an address, and nothing is sent.</summary>
    [Fact]
    public async Task Deliver_ClientMessage_IsSkippedAsUnsupported()
    {
        var harness = new PluginHarness();
        var plugin = harness.Plugin();

        var withoutAddress = await plugin.DeliverAsync(Client(null), CancellationToken.None);
        var withPhone = await plugin.DeliverAsync(
            Client(NotificationRecipient.Create(NotificationRecipientKind.Phone, "+15005550009")), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.Skipped, withoutAddress.Outcome);
        Assert.Equal(DeliveryPlan.AudienceNotSupported, withoutAddress.Reason);
        Assert.Equal(NotificationDeliveryOutcome.Skipped, withPhone.Outcome);
        Assert.Equal(DeliveryPlan.AudienceNotSupported, withPhone.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A message never leaks a secret: a text that names the bot token, its secret part alone, and a card number sends
    /// none of them, and neither the logs nor the answer hold the token or a chat id.
    /// </summary>
    [Fact]
    public async Task Deliver_TextWithSecrets_SendsNoSecretAndLogsNone()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);
        var text = "Token " + TelegramSamples.BotToken + " part " + TelegramSamples.BotTokenSecret + " card 4111 1111 1111 1111";

        var result = await harness.Plugin().DeliverAsync(Staff(text: text), CancellationToken.None);

        var sent = BodyOf(Assert.Single(harness.Server.Requests)).GetProperty("text").GetString()!;
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, sent, StringComparison.Ordinal);
        Assert.DoesNotContain("4111 1111 1111 1111", sent, StringComparison.Ordinal);
        Assert.Contains(MessageSafety.Redacted, sent, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.OperatorChat, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, result.Reason ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A refused token names neither the token, the address nor a chat id in the logs or the reason.</summary>
    [Fact]
    public async Task Deliver_FailedSend_LeaksNothingInTheLogsOrTheReason()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.Unauthorized, TelegramSamples.Unauthorized);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal("telegram_401", result.Reason);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.SendMessagePath, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.OperatorChat, harness.Logger.AllText, StringComparison.Ordinal);
        Assert.DoesNotContain(PaidText, harness.Logger.AllText, StringComparison.Ordinal);
    }

    /// <summary>A missing setting sends nothing, never throws, and asks the host to retry once the operator has fixed it.</summary>
    [Fact]
    public async Task Deliver_NotConfigured_AnswersRetryLaterWithoutACall()
    {
        var harness = new PluginHarness().With("bot_token", null);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(NotificationDeliveryOutcome.RetryLater, result.Outcome);
        Assert.Equal(FailureReasons.NotConfigured, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A malformed token is refused before any call, and the warning does not echo it.</summary>
    [Fact]
    public async Task Deliver_MalformedToken_AnswersRetryLaterWithoutEchoingIt()
    {
        const string malformed = "123456789:short/../../evil";
        var harness = new PluginHarness().With("bot_token", malformed);

        var result = await harness.Plugin().DeliverAsync(Staff(), CancellationToken.None);

        Assert.Equal(FailureReasons.NotConfigured, result.Reason);
        Assert.Empty(harness.Server.Requests);
        Assert.DoesNotContain(malformed, harness.Logger.AllText, StringComparison.Ordinal);
    }
}
