using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Application;

/// <summary>The Test Connection check: it reads the bot with <c>getMe</c> and sends no message.</summary>
public sealed class TelegramConnectionStatusTests
{
    /// <summary>A valid token is healthy, the detail names the bot's username but not the token, and no message is sent.</summary>
    [Fact]
    public async Task Status_ValidToken_IsHealthy()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Get, TelegramSamples.GetMePath, HttpStatusCode.OK, TelegramSamples.Me);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Contains("@hostpanel_alerts_bot", report.Detail ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, report.Detail ?? string.Empty, StringComparison.Ordinal);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal(TelegramSamples.GetMePath, request.Path);
    }

    /// <summary>A token of an account that is not a bot is degraded.</summary>
    [Fact]
    public async Task Status_NotABot_IsDegraded()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Get, TelegramSamples.GetMePath, HttpStatusCode.OK, TelegramSamples.MeNotABot);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Degraded, report.Health);
    }

    /// <summary>A refused token is unavailable, and the detail holds neither the token nor Telegram's text.</summary>
    [Fact]
    public async Task Status_RefusedToken_IsUnavailable()
    {
        var harness = new PluginHarness();
        harness.Server.Reply(HttpMethod.Get, TelegramSamples.GetMePath, HttpStatusCode.Unauthorized, TelegramSamples.Unauthorized);

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, report.Detail ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A malformed token is unavailable before any call, and the detail does not echo the value.</summary>
    [Fact]
    public async Task Status_MalformedToken_IsUnavailableWithoutACall()
    {
        var harness = new PluginHarness().With("bot_token", "not-a-token-value");

        var report = await harness.Plugin().GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.DoesNotContain("not-a-token-value", report.Detail ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(harness.Server.Requests);
    }
}
