using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;

namespace Innovayse.Hostpanel.Plugins.Telegram.Tests.Domain;

/// <summary>The store keys of a delivery.</summary>
public sealed class DeliveryKeysTests
{
    /// <summary>Every key fits the store's rules and holds no chat id, whatever the event id.</summary>
    [Fact]
    public void Keys_AreValidStoreKeysWithoutTheChatId()
    {
        var eventId = new string('e', 128);
        var keys = new[]
        {
            DeliveryKeys.Done(eventId, "-1001234567890"),
            DeliveryKeys.Lock(eventId, "@hostpanel_ops"),
        };

        Assert.All(keys, key => Assert.True(PluginStoreKeys.IsValidKey(key), key));
        Assert.All(keys, key => Assert.DoesNotContain("1234567890", key, StringComparison.Ordinal));
        Assert.All(keys, key => Assert.DoesNotContain("hostpanel_ops", key, StringComparison.Ordinal));
    }

    /// <summary>Another chat or another event gives another key.</summary>
    [Fact]
    public void Done_DiffersPerEventAndRecipient()
    {
        var key = DeliveryKeys.Done("e1", "-1001");

        Assert.NotEqual(key, DeliveryKeys.Done("e1", "-1002"));
        Assert.NotEqual(key, DeliveryKeys.Done("e2", "-1001"));
        Assert.Equal(key, DeliveryKeys.Done("e1", "-1001"));
    }
}
