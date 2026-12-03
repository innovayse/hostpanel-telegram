using Innovayse.Hostpanel.Plugins.Telegram.Domain;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>The shape of a bot token, the only text the plugin places in a request path.</summary>
public sealed class BotTokensTests
{
    /// <summary>The shape BotFather gives is accepted.</summary>
    [Fact]
    public void IsBotToken_BotFatherShape_IsAccepted()
    {
        Assert.True(BotTokens.IsBotToken("123456789:AAEtestTOKENsecretPART0123456789abcd"));
        Assert.True(BotTokens.IsBotToken("1:AAE_test-TOKENsecretPART0123456789ab"));
    }

    /// <summary>Anything else, above all a value that could change the request address, is refused.</summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AAEtestTOKENsecretPART0123456789abcd")]
    [InlineData(":AAEtestTOKENsecretPART0123456789abcd")]
    [InlineData("0123:AAEtestTOKENsecretPART0123456789abcd")]
    [InlineData("12a:AAEtestTOKENsecretPART0123456789abcd")]
    [InlineData("123456789:short")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789/abcd")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789.abcd")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789?abcd")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789%2Fab")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789:abcd")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789 abcd")]
    public void IsBotToken_OtherValues_AreRefused(string? value)
    {
        Assert.False(BotTokens.IsBotToken(value));
    }
}
