using Innovayse.Hostpanel.Plugins.Telegram.Domain;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>The last check on a message: no secret, no card number, no more than Telegram accepts.</summary>
public sealed class MessageSafetyTests
{
    /// <summary>A secret in the body is replaced.</summary>
    [Fact]
    public void Clean_Secret_IsRedacted()
    {
        var body = MessageSafety.Clean("token abcdefgh12345678 here", ["abcdefgh12345678"]);

        Assert.Equal("token [redacted] here", body);
    }

    /// <summary>A card number that passes the Luhn check is replaced, grouped or not.</summary>
    /// <param name="card">The card number as written.</param>
    [Theory]
    [InlineData("4111111111111111")]
    [InlineData("4111 1111 1111 1111")]
    [InlineData("4111-1111-1111-1111")]
    [InlineData("378282246310005")]
    public void Clean_CardNumber_IsRedacted(string card)
    {
        var body = MessageSafety.Clean("paid with " + card, []);

        Assert.Equal("paid with [redacted]", body);
    }

    /// <summary>A long number that fails the Luhn check, such as an order number, stays.</summary>
    [Fact]
    public void Clean_NonCardDigits_Stay()
    {
        Assert.Equal("order 4111111111111112", MessageSafety.Clean("order 4111111111111112", []));
    }

    /// <summary>A short value is not treated as a secret, so ordinary words are not redacted.</summary>
    [Fact]
    public void Clean_ShortSecret_IsIgnored()
    {
        Assert.Equal("New order", MessageSafety.Clean("New order", ["New"]));
    }

    /// <summary>A body longer than Telegram accepts is cut.</summary>
    [Fact]
    public void Clean_LongBody_IsCutToTheLimit()
    {
        Assert.Equal(MessageSafety.MaxBodyLength, MessageSafety.Clean(new string('a', 5000), []).Length);
    }

    /// <summary>A cut never splits a surrogate pair, so Telegram never receives half a character.</summary>
    [Fact]
    public void Clean_LongBodyEndingInAnEmoji_DoesNotSplitIt()
    {
        var body = new string('a', MessageSafety.MaxBodyLength - 1) + "\U0001F600" + "tail";

        var cleaned = MessageSafety.Clean(body, []);

        Assert.Equal(MessageSafety.MaxBodyLength - 1, cleaned.Length);
        Assert.False(char.IsHighSurrogate(cleaned[^1]));
    }

    /// <summary>The secrets of a bot token are the whole token and its secret part, so either alone is redacted.</summary>
    [Fact]
    public void SecretsOf_BotToken_GivesTheTokenAndItsSecretPart()
    {
        const string token = "123456789:AAEtestTOKENsecretPART0123456789abcd";

        var secrets = MessageSafety.SecretsOf(token);

        Assert.Equal(new[] { token, "AAEtestTOKENsecretPART0123456789abcd" }, secrets);
        Assert.Equal("a [redacted] b", MessageSafety.Clean("a AAEtestTOKENsecretPART0123456789abcd b", secrets));
        Assert.Equal("a [redacted] b", MessageSafety.Clean("a " + token + " b", secrets));
        Assert.Empty(MessageSafety.SecretsOf(null));
    }
}
