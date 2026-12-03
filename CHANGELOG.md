# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-02

### Added

- Telegram notification channel (`telegram`, type `App`) built on `Hostpanel.Sdk` 3.19.0, pinned exactly, for host
  0.12.0 and later. It implements the SDK notification channel contract (`INotificationChannelPlugin`, capability
  `notificationChannel`): the host chooses which events reach the channel and calls `DeliverAsync` from its outbox.
- Staff messages posted by the operator's bot to every configured chat (numeric chat id or public `@username`), rendered
  from a template with `{text}`, `{number}` and `{link}` and sent as plain text with link previews off. Client messages
  are skipped (`audience_not_supported`): the host gives a client's phone or e-mail, and a bot can only write to a chat.
- Each event is sent once per chat, keyed by the event id in the plugin store. A 429 is waited out in the call when
  `retry_after` is 5 seconds or less, otherwise answered as a retry with Telegram's wait. A refusal fails the message
  with `telegram_<error code>` or `chat_migrated`; an unknown outcome fails with `outcome_unknown` and is never resent.
- `POST /test` (admin) sends a real test message; Test Connection calls `getMe` without sending anything.
- The bot token is a secret setting, checked against the BotFather shape before it is placed in a request path, and
  never written to a log, an exception, a reason or a reply; neither is any Bot API address or Telegram's description.
