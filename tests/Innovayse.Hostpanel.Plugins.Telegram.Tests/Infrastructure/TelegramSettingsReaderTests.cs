using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Telegram.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Infrastructure;

/// <summary>Reading and checking the settings.</summary>
public sealed class TelegramSettingsReaderTests
{
    /// <summary>Builds a reader on valid settings with some changed.</summary>
    /// <param name="changes">The settings to change; a <see langword="null"/> value removes one.</param>
    /// <returns>The reader.</returns>
    private static TelegramSettingsReader Reader(params (string Key, string? Value)[] changes)
    {
        var settings = new Dictionary<string, string?>
        {
            ["bot_token"] = TelegramSamples.BotToken,
            ["operator_chat_ids"] = TelegramSamples.OperatorChat,
        };
        foreach (var (key, value) in changes)
        {
            settings[key] = value;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>("integration:telegram:" + s.Key, s.Value)))
            .Build();
        return new TelegramSettingsReader(configuration);
    }

    /// <summary>Valid settings read; the template is blank by default.</summary>
    [Fact]
    public void Read_ValidSettings_UseTheDefaults()
    {
        var client = Reader().ReadClient();
        var notifications = Reader().ReadNotifications();

        Assert.Equal(TelegramSamples.BotToken, client.BotToken);
        Assert.Equal(new[] { TelegramSamples.OperatorChat }, notifications.OperatorChatIds);
        Assert.Null(notifications.OperatorTemplate);
    }

    /// <summary>A token with spaces around it is trimmed.</summary>
    [Fact]
    public void ReadClient_TokenWithSpaces_IsTrimmed()
    {
        Assert.Equal(TelegramSamples.BotToken, Reader(("bot_token", "  " + TelegramSamples.BotToken + "\n")).ReadClient().BotToken);
    }

    /// <summary>A missing or malformed token fails, and the message never holds the value.</summary>
    /// <param name="value">The setting value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("AAEtestTOKENsecretPART0123456789abcd")]
    [InlineData("123456789:short")]
    [InlineData("123456789:AAEtestTOKENsecretPART0123456789/../x")]
    [InlineData("123456789:AAEtestTOKENsecretPART01234567?89abcd")]
    [InlineData("0123:AAEtestTOKENsecretPART0123456789abcd")]
    public void ReadClient_BadToken_FailsWithoutTheValue(string? value)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Reader(("bot_token", value)).ReadClient());

        if (!string.IsNullOrWhiteSpace(value))
        {
            Assert.DoesNotContain(value.Trim(), ex.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>A chat id that is neither a number nor a public username fails, and a list is read in order without duplicates.</summary>
    [Fact]
    public void ReadNotifications_ChatList_IsCheckedAndDeduplicated()
    {
        Assert.Throws<InvalidOperationException>(() => Reader(("operator_chat_ids", "-100123, not a chat/")).ReadNotifications());

        var chats = Reader(("operator_chat_ids", "-1001234567890, @hostpanel_ops\n-1001234567890 12345")).ReadNotifications().OperatorChatIds;

        Assert.Equal(new[] { "-1001234567890", "@hostpanel_ops", "12345" }, chats);
    }

    /// <summary>The template keeps its line breaks.</summary>
    [Fact]
    public void ReadNotifications_Template_KeepsItsLines()
    {
        var template = Reader(("operator_template", "{text}\n\n{link}")).ReadNotifications().OperatorTemplate;

        Assert.Equal("{text}\n\n{link}", template);
    }

    /// <summary>The reader reads only the keys the code declares.</summary>
    [Fact]
    public void ConfigKeys_AreTheThreeSettings()
    {
        Assert.Equal(new[] { "bot_token", "operator_chat_ids", "operator_template" }, TelegramConfigKeys.All);
    }
}
