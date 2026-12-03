using System.Net;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Application;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Application;

/// <summary>The one route: the admin's test message. The plugin uses no webhook, so it serves no callback.</summary>
public sealed class TelegramEndpointTests
{
    /// <summary>Builds a call.</summary>
    /// <param name="harness">The harness whose store the call carries.</param>
    /// <param name="area">The panel.</param>
    /// <param name="route">The route.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    private static PluginCall Call(PluginHarness harness, PluginArea area, string route, string body)
    {
        return new PluginCall
        {
            Area = area,
            Method = PluginRouteMethod.Post,
            Route = route,
            Language = "en",
            Caller = new PluginCaller { UserRef = "admin" },
            Host = new PlainHostApi(),
            Store = harness.Store,
            Headers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
            Body = Encoding.UTF8.GetBytes(body),
            ContentType = "application/json",
        };
    }

    /// <summary>Reads a property of the JSON body of a request the plugin sent, as text.</summary>
    /// <param name="request">The recorded request.</param>
    /// <param name="name">The property.</param>
    /// <returns>The value as raw JSON text without quotes.</returns>
    private static string PropertyOf(RecordedRequest request, string name)
    {
        using var document = JsonDocument.Parse(request.Body);
        var value = document.RootElement.GetProperty(name);
        return value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
    }

    /// <summary>The test message is sent to the chat in the body and answered with the message id and the masked chat.</summary>
    [Fact]
    public async Task Test_SendsATestMessageToTheGivenChat()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, "{\"chatId\":\"" + TelegramSamples.SecondOperatorChat + "\"}"),
            CancellationToken.None);

        Assert.Equal(PluginReplyKind.Json, reply.Kind);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal(TelegramSamples.SecondOperatorChat, PropertyOf(request, "chat_id"));
        Assert.Equal(TelegramNotifier.TestMessage, PropertyOf(request, "text"));
    }

    /// <summary>A numeric chat id in the body may be a JSON number.</summary>
    [Fact]
    public async Task Test_NumericChatIdAsANumber_IsAccepted()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, "{\"chatId\":-1009876543210}"),
            CancellationToken.None);

        Assert.Equal(PluginReplyKind.Json, reply.Kind);
        Assert.Equal("-1009876543210", PropertyOf(Assert.Single(harness.Server.Requests), "chat_id"));
    }

    /// <summary>Without a chat in the body, the test message goes to the first operator chat.</summary>
    [Fact]
    public async Task Test_WithoutAChat_SendsToTheFirstOperatorChat()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, string.Empty),
            CancellationToken.None);

        Assert.Equal(TelegramSamples.OperatorChat, PropertyOf(Assert.Single(harness.Server.Requests), "chat_id"));
    }

    /// <summary>A value that is not a chat id is refused before any call.</summary>
    [Fact]
    public async Task Test_InvalidChat_IsRefusedWithoutACall()
    {
        var harness = new PluginHarness();

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, "{\"chatId\":\"../getUpdates\"}"),
            CancellationToken.None);

        Assert.Equal(PluginReplyKind.Problem, reply.Kind);
        Assert.Equal("invalid_chat", reply.Code);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A body that is not a JSON object is refused.</summary>
    [Fact]
    public async Task Test_InvalidBody_IsRefused()
    {
        var harness = new PluginHarness();

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, "[1,2]"),
            CancellationToken.None);

        Assert.Equal("invalid_body", reply.Code);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A refused token is answered as a problem that holds neither the token nor the address.</summary>
    [Fact]
    public async Task Test_RefusedToken_AnswersAProblemWithoutSecrets()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.Unauthorized, TelegramSamples.Unauthorized);

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, string.Empty),
            CancellationToken.None);

        Assert.Equal("telegram_refused", reply.Code);
        Assert.Equal(502, reply.Status);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, reply.Detail ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("Unauthorized", reply.Detail ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A long flood wait is answered 503, without waiting it out.</summary>
    [Fact]
    public async Task Test_RateLimited_AnswersServiceUnavailable()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, TelegramSamples.TooManyRequests(60));

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, string.Empty),
            CancellationToken.None);

        Assert.Equal("telegram_rate_limited", reply.Code);
        Assert.Equal(503, reply.Status);
        Assert.Equal(1, harness.Server.Count(HttpMethod.Post, TelegramSamples.SendMessagePath));
    }

    /// <summary>An unconfigured plugin answers 409 naming the setting, not its value.</summary>
    [Fact]
    public async Task Test_NotConfigured_AnswersConflict()
    {
        var harness = new PluginHarness().With("bot_token", null);

        var reply = await harness.Plugin().HandleAsync(
            Call(harness, PluginArea.Admin, TelegramNotificationPlugin.TestRoute, string.Empty),
            CancellationToken.None);

        Assert.Equal(409, reply.Status);
        Assert.Equal("not_configured", reply.Code);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A route the plugin does not serve, a callback included, is answered 404.</summary>
    [Theory]
    [InlineData(PluginArea.Client, "/anything")]
    [InlineData(PluginArea.Callback, "/webhook")]
    public async Task Handle_UnknownRoute_IsNotFound(PluginArea area, string route)
    {
        var harness = new PluginHarness();

        var reply = await harness.Plugin().HandleAsync(Call(harness, area, route, string.Empty), CancellationToken.None);

        Assert.Equal(404, reply.Status);
    }
}
