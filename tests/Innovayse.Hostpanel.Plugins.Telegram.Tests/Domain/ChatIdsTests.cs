using Innovayse.Hostpanel.Plugins.Telegram.Domain;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>The chat ids the plugin accepts.</summary>
public sealed class ChatIdsTests
{
    /// <summary>A user, group, supergroup or channel id, or a public username, is a chat id.</summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData("123456789")]
    [InlineData("-123456789")]
    [InlineData("-1001234567890")]
    [InlineData("@hostpanel_ops")]
    [InlineData("@abcde")]
    public void IsChatId_Accepted(string value)
    {
        Assert.True(ChatIds.IsChatId(value));
    }

    /// <summary>Anything else, and anything that could change a request address, is refused.</summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-0")]
    [InlineData("-")]
    [InlineData("0123")]
    [InlineData("12a")]
    [InlineData("+123")]
    [InlineData("99999999999999999999")]
    [InlineData("@abc")]
    [InlineData("@1abcde")]
    [InlineData("@abc-de")]
    [InlineData("@abcdefghijklmnopqrstuvwxyz0123456")]
    [InlineData("hostpanel_ops")]
    [InlineData("../getUpdates")]
    public void IsChatId_Refused(string? value)
    {
        Assert.False(ChatIds.IsChatId(value));
    }

    /// <summary>A list is split on commas and white space, keeps its order and drops duplicates; one bad entry fails it.</summary>
    [Fact]
    public void TryParseList_ReadsAList()
    {
        Assert.True(ChatIds.TryParseList(" -100123 ,@abcdef\n-100123 ", out var chats));
        Assert.Equal(new[] { "-100123", "@abcdef" }, chats);

        Assert.True(ChatIds.TryParseList("  ", out var none));
        Assert.Empty(none);

        Assert.False(ChatIds.TryParseList("-100123, nope", out var failed));
        Assert.Empty(failed);
    }

    /// <summary>A masked chat id keeps only its last four characters.</summary>
    [Fact]
    public void Mask_KeepsTheTail()
    {
        Assert.Equal("***7890", ChatIds.Mask("-1001234567890"));
        Assert.Equal("***", ChatIds.Mask("123"));
    }
}
