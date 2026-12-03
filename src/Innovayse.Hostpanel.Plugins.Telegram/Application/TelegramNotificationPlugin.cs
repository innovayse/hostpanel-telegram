using System.Net;
using Hostpanel.Sdk.Plugins.Endpoints;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Notifications;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.Telegram.Domain;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Telegram.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure;
using Innovayse.Hostpanel.Plugins.Telegram.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Telegram.Application;

/// <summary>
/// Telegram notification channel. The host decides which business events reach it (staff choose them per channel in the
/// admin panel) and hands each one over as a <see cref="NotificationMessage"/> through
/// <see cref="INotificationChannelPlugin.DeliverAsync"/>. A staff message is posted by the operator's bot to every
/// operator chat; a client message is skipped, because the host's client address is a phone number or an e-mail address
/// and a bot can only write to a chat. The message is the host's own text, or the operator's template with the record
/// number and the admin link, sent as plain text once per event id and chat (see <see cref="TelegramNotifier"/>). It
/// answers one route: the admin's <c>POST /test</c>, which sends a real test message. The admin's Test Connection button
/// reads the bot with <c>getMe</c> without sending anything (<see cref="IPluginStatus"/>). It uses no webhook. Configured
/// from the admin Integrations page through the <c>integration:telegram:*</c> settings; the bot token is a secret
/// setting, stored encrypted by the host, and since it is part of every Bot API address no address is ever logged.
/// </summary>
public sealed class TelegramNotificationPlugin : IPluginEndpoints, IPluginStatus, INotificationChannelPlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "telegram";

    /// <summary>The admin route that sends a test message.</summary>
    public const string TestRoute = "/test";

    /// <summary>Reads the settings.</summary>
    private readonly TelegramSettingsReader _settings;

    /// <summary>The plugin store the idempotency markers live in.</summary>
    private readonly IPluginStore _store;

    /// <summary>Structured logger.</summary>
    private readonly ILogger<TelegramNotificationPlugin> _logger;

    /// <summary>HTTP client used for every call to Telegram.</summary>
    private readonly HttpClient _http;

    /// <summary>The clock the back off and the request deadlines run on.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes the plugin; called by the plugin activator through its public constructor.</summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClientFactory">Factory for the outbound HTTP client.</param>
    /// <param name="store">
    /// The plugin-wide store; the host's activator passes it because this public constructor asks for it.
    /// </param>
    public TelegramNotificationPlugin(
        IConfiguration configuration,
        ILogger<TelegramNotificationPlugin> logger,
        IHttpClientFactory httpClientFactory,
        IPluginStore store)
        : this(configuration, logger, httpClientFactory.CreateClient(PluginId), TimeProvider.System, store)
    {
    }

    /// <summary>
    /// Test seam: initializes the plugin with an explicit HTTP client and clock. Internal, so the activator only ever
    /// sees the factory constructor.
    /// </summary>
    /// <param name="configuration">Composed configuration carrying the integration settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="httpClient">HTTP client used for Telegram calls.</param>
    /// <param name="time">The clock the back off and the request deadlines run on.</param>
    /// <param name="store">The plugin store the idempotency markers live in.</param>
    internal TelegramNotificationPlugin(
        IConfiguration configuration,
        ILogger<TelegramNotificationPlugin> logger,
        HttpClient httpClient,
        TimeProvider time,
        IPluginStore store)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(store);

        _settings = new TelegramSettingsReader(configuration);
        _logger = logger;
        _http = httpClient;
        _time = time;
        _store = store;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Never throws for a failed message or a missing setting: an unconfigured plugin answers a retry (the operator may
    /// still fix the settings), and every other outcome is an answer built by <see cref="TelegramNotifier"/>.
    /// </remarks>
    public async Task<NotificationDeliveryResult> DeliverAsync(NotificationMessage message, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(message);

        TelegramNotifier notifier;
        try
        {
            notifier = CreateNotifier(out _);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Telegram sent nothing for event {EventId}: {Reason}", message.EventId, ex.Message);
            return NotificationDeliveryResult.RetryLater(reason: FailureReasons.NotConfigured);
        }

        return await notifier.DeliverAsync(message, _store, ct);
    }

    /// <inheritdoc/>
    public async Task<PluginReply> HandleAsync(PluginCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (call.Area == PluginArea.Admin && call.Method == PluginRouteMethod.Post && call.Route == TestRoute)
        {
            TelegramNotifier notifier;
            NotificationOptions options;
            try
            {
                notifier = CreateNotifier(out options);
            }
            catch (InvalidOperationException ex)
            {
                return PluginReply.Problem((int)HttpStatusCode.Conflict, "not_configured", ex.Message);
            }

            return await new TelegramTestMessageEndpoint(notifier, options.OperatorChatIds.FirstOrDefault()).HandleAsync(call, ct);
        }

        return PluginReply.Problem((int)HttpStatusCode.NotFound, "route_not_found");
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the bot with <c>getMe</c>, so a wrong or revoked token shows as unavailable, and an account that is not a
    /// bot as degraded. It sends no message; the admin's <c>POST /test</c> does. The detail never carries the token or a
    /// Telegram body; it names the bot's public username.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        TelegramApiClient client;
        try
        {
            client = CreateClient();
        }
        catch (InvalidOperationException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, ex.Message);
        }

        try
        {
            var bot = await client.GetMeAsync(ct);
            if (!bot.IsBot)
            {
                return new PluginStatusReport(PluginHealth.Degraded, "The token does not belong to a bot.");
            }

            return new PluginStatusReport(
                PluginHealth.Healthy,
                bot.Username is { } username && ChatIds.IsChatId("@" + username)
                    ? $"Telegram accepted the bot token of @{username}."
                    : "Telegram accepted the bot token.");
        }
        catch (TelegramApiException ex) when (ex.Kind == TelegramFailureKind.Refused)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, "Telegram refused the bot token.");
        }
        catch (TelegramApiException ex)
        {
            return new PluginStatusReport(PluginHealth.Unavailable, ex.Message);
        }
    }

    /// <summary>Builds the Telegram client from the settings.</summary>
    /// <returns>The client.</returns>
    /// <exception cref="InvalidOperationException">The bot token is missing or malformed.</exception>
    private TelegramApiClient CreateClient()
    {
        return new TelegramApiClient(_http, new PluginHttp(_time), _settings.ReadClient(), _time);
    }

    /// <summary>Builds the notifier from the settings.</summary>
    /// <param name="options">What the operator chose.</param>
    /// <returns>The notifier.</returns>
    /// <exception cref="InvalidOperationException">A setting is missing or malformed.</exception>
    private TelegramNotifier CreateNotifier(out NotificationOptions options)
    {
        var clientOptions = _settings.ReadClient();
        options = _settings.ReadNotifications();
        var client = new TelegramApiClient(_http, new PluginHttp(_time), clientOptions, _time);
        return new TelegramNotifier(client, options, MessageSafety.SecretsOf(clientOptions.BotToken), _time, _logger);
    }
}
