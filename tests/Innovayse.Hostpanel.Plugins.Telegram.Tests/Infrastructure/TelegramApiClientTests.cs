using System.Net;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Infrastructure;

/// <summary>The Bot API client: the address, the reading of answers, and what a failure reveals.</summary>
public sealed class TelegramApiClientTests
{
    /// <summary>The stub Telegram server.</summary>
    private readonly StubHttpServer _server = new();

    /// <summary>Builds the client on the sample token.</summary>
    /// <returns>The client.</returns>
    private TelegramApiClient Client()
    {
        var time = new FakeTimeProvider();
        return new TelegramApiClient(new HttpClient(_server), new PluginHttp(time), new TelegramClientOptions(TelegramSamples.BotToken), time);
    }

    /// <summary>Asserts a failure reveals neither the token, the address, the chat, the text nor Telegram's description.</summary>
    /// <param name="ex">The failure.</param>
    /// <param name="description">Telegram's description in the answer.</param>
    private static void AssertRevealsNothing(TelegramApiException ex, string description)
    {
        Assert.DoesNotContain(TelegramSamples.BotTokenSecret, ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("api.telegram.org", ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(TelegramSamples.OperatorChat, ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret body", ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(description, ex.Message, StringComparison.Ordinal);
        Assert.Null(ex.InnerException);
    }

    /// <summary>A sent message is read from the documented success envelope, posted to api.telegram.org as JSON.</summary>
    [Fact]
    public async Task Send_Ok_ReadsTheMessageId()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, TelegramSamples.MessageSent);

        var sent = await Client().SendMessageAsync(TelegramSamples.OperatorChat, "Hi there", CancellationToken.None);

        Assert.Equal(42, sent.MessageId);
        var request = Assert.Single(_server.Requests);
        Assert.Equal("api.telegram.org", request.Host);
        Assert.Equal(TelegramSamples.SendMessagePath, request.Path);
        Assert.StartsWith("application/json", request.Headers["Content-Type"], StringComparison.Ordinal);
        Assert.False(request.Headers.ContainsKey("Authorization"));
    }

    /// <summary>A 429 is a rate limit that carries <c>parameters.retry_after</c>.</summary>
    [Fact]
    public async Task Send_TooManyRequests_IsARetryableRateLimitWithRetryAfter()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, TelegramSamples.TooManyRequests(7));

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "x", CancellationToken.None));

        Assert.Equal(TelegramFailureKind.RateLimited, ex.Kind);
        Assert.True(ex.IsRetryable);
        Assert.Equal(TimeSpan.FromSeconds(7), ex.RetryAfter);
        Assert.Equal(429, ex.ErrorCode);
    }

    /// <summary>A 429 whose body names no wait falls back to the <c>Retry-After</c> header.</summary>
    [Fact]
    public async Task Send_TooManyRequestsWithOnlyAHeader_UsesTheHeader()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.TooManyRequests, "{\"ok\":false,\"error_code\":429}", retryAfterSeconds: 4);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "x", CancellationToken.None));

        Assert.Equal(TimeSpan.FromSeconds(4), ex.RetryAfter);
    }

    /// <summary>A vendor error is refused with Telegram's code, and the message reveals nothing else.</summary>
    [Fact]
    public async Task Send_VendorError_RevealsOnlyTheCode()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.BadRequest, TelegramSamples.ChatNotFound);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "secret body", CancellationToken.None));

        Assert.Equal(TelegramFailureKind.Refused, ex.Kind);
        Assert.False(ex.IsRetryable);
        Assert.Equal(400, ex.ErrorCode);
        Assert.False(ex.ChatMigrated);
        AssertRevealsNothing(ex, "chat not found");
    }

    /// <summary>A migrated group is a refusal that says so.</summary>
    [Fact]
    public async Task Send_ChatMigrated_IsFlagged()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.BadRequest, TelegramSamples.ChatMigrated);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "x", CancellationToken.None));

        Assert.True(ex.ChatMigrated);
        AssertRevealsNothing(ex, "upgraded to a supergroup");
    }

    /// <summary>A 500 leaves the outcome unknown, and is not retryable.</summary>
    [Fact]
    public async Task Send_ServerError_IsUncertain()
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.InternalServerError, TelegramSamples.InternalError);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "x", CancellationToken.None));

        Assert.Equal(TelegramFailureKind.Uncertain, ex.Kind);
        Assert.False(ex.IsRetryable);
    }

    /// <summary>A dropped connection is uncertain and reveals no address, even though the transport fault named one.</summary>
    [Fact]
    public async Task Send_DroppedConnection_IsUncertainAndRevealsNoAddress()
    {
        _server.Drop(HttpMethod.Post, TelegramSamples.SendMessagePath);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "secret body", CancellationToken.None));

        Assert.Equal(TelegramFailureKind.Uncertain, ex.Kind);
        AssertRevealsNothing(ex, "connection reset");
    }

    /// <summary>A success answer without a message id, or with <c>ok</c> false, is unreadable.</summary>
    /// <param name="body">The answer body.</param>
    [Theory]
    [InlineData("{\"ok\":true,\"result\":{}}")]
    [InlineData("{\"ok\":false}")]
    [InlineData("not json")]
    public async Task Send_UnexpectedSuccessBody_IsUnreadable(string body)
    {
        _server.Reply(HttpMethod.Post, TelegramSamples.SendMessagePath, HttpStatusCode.OK, body);

        var ex = await Assert.ThrowsAsync<TelegramApiException>(() => Client().SendMessageAsync(TelegramSamples.OperatorChat, "x", CancellationToken.None));

        Assert.Equal(TelegramFailureKind.UnreadableAnswer, ex.Kind);
    }

    /// <summary><c>getMe</c> reads the bot's id, username and bot flag.</summary>
    [Fact]
    public async Task GetMe_ReadsTheBot()
    {
        _server.Reply(HttpMethod.Get, TelegramSamples.GetMePath, HttpStatusCode.OK, TelegramSamples.Me);

        var bot = await Client().GetMeAsync(CancellationToken.None);

        Assert.Equal(123456789, bot.Id);
        Assert.Equal("hostpanel_alerts_bot", bot.Username);
        Assert.True(bot.IsBot);
    }
}
