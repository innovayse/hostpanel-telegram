# Hostpanel Telegram plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Operator guide](docs/operator-guide.md) |
[Discord](https://discord.gg/NfqTkyTgD)

A Telegram notification channel for [Hostpanel](https://github.com/innovayse/hostpanel), owned and published by
Innovayse. It implements the SDK's notification channel contract (`INotificationChannelPlugin`, capability
`notificationChannel`): the host decides which business events (a new order, a paid invoice, a ticket, a failed
provisioning, a contact form message, ...) go to the channel, writes each message to its own outbox and delivers it from a
background queue; the plugin's bot posts it to the staff chats. It is an external plugin: a separate .NET class library
that references only the published `Hostpanel.Sdk` package and is never added to the host.

- Plugin id: `telegram`, type `App`, manifest version 2, capabilities `endpoints` and `notificationChannel`.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned exactly (`[3.19.0]`) in `Directory.Packages.props`.
  Minimum host 0.12.0.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## What it does

| Operation | Bot API | Notes |
|---|---|---|
| Deliver a message (`DeliverAsync`) | `POST https://api.telegram.org/bot<token>/sendMessage` | JSON body `chat_id`, `text`, `link_preview_options: {"is_disabled": true}`; no `parse_mode`, so the text is plain. A staff message goes to every operator chat, once per event id and chat. A client message is skipped. |
| Test message (`POST /test`, admin) | same | Sends a fixed text to the chat in the body (`{"chatId":"-100..."}`) or the first operator chat. |
| Test Connection | `GET .../getMe` | Reads the bot; sends nothing. |

There is no webhook: the plugin only sends, so it declares no callback route and never reads updates.

The text is the operator's template, rendered with `{text}` (the host's message), `{number}` (the record number) and
`{link}` (the admin panel link). The default is `{text}` and `{link}` on two lines.

What the host is answered:

| Situation | Answer |
|---|---|
| Every chat was sent, now or by an earlier delivery of the same event id | `Delivered` |
| Telegram answered 429 and the in-call back off (only when `retry_after` is 5 s or less, up to three sends) did not help, another delivery holds the chat, or the plugin is not configured | `RetryLater`, with Telegram's `retry_after` (or `Retry-After` header) when given |
| Telegram refused (4xx other than 429), or the outcome is unknown (timeout, dropped connection, 5xx) | `Failed`, reason `telegram_<code>`, `chat_migrated`, `refused`, `outcome_unknown` or `unreadable_answer`; never sent again |
| Client message, or no operator chat | `Skipped`, reason `audience_not_supported` or `no_recipient` |

## Security

- The bot token is a `secret` setting (stored encrypted by the host). It is part of every Bot API path, so it is accepted
  only in BotFather's shape (`<digits>:<letters, digits, _ or ->`), which cannot change the address called.
- No request address, `HttpRequestMessage` or transport exception text reaches a log line, an exception or a reply:
  `PluginHttp` replaces transport faults with fixed messages and `TelegramApiException` holds only fixed words, the HTTP
  status and Telegram's numeric `error_code`. Telegram's `description` is not even deserialised.
- The host registers each plugin's named HTTP client without the factory's request logging (generic host change made
  together with this plugin), so the address is not logged below the plugin either.
- A message is cleaned before it leaves: the token (whole, or its secret part alone) and any Luhn-valid card number are
  replaced with `[redacted]`, and it is cut to 4096 characters without splitting a surrogate pair.
- Plain text, no parse mode: nothing an operator or the host writes is read as HTML or Markdown. Link previews are off,
  so Telegram's servers never fetch the admin panel address.
- Chat ids never reach a log or a store key (keys are SHA-256 hashes); the test reply shows only the last four characters.

## Assumptions to verify

Checked against the official Bot API page (<https://core.telegram.org/bots/api>): the `ok`/`description`/`error_code`
envelope, the optional `parameters` (`ResponseParameters`), the token shape (`123456:ABC-DEF1234ghIkl-zyx57W2v1u123ew11`)
and chat ids fitting a signed 64-bit integer. Still to verify against a live bot or the full reference:

1. `sendMessage` accepts `link_preview_options` with `is_disabled` (Bot API 7.0 and later) and ignores nothing else we send.
2. The `text` limit is 4096 characters counted in UTF-16 code units; the plugin cuts at 4096 code units.
3. `ResponseParameters.retry_after` is in seconds and is present on every 429; a `Retry-After` header is used only as a fallback.
4. A 5xx from `api.telegram.org` may follow a posted message, so it is treated as an unknown outcome and never resent. If
   Telegram documents a 502/503 as "not processed", it could become retryable.
5. `error_code` is documented as "subject to change"; it is used only in the reason code, never to decide behaviour (the
   HTTP status decides).
6. `getMe` now returns `BotFullInfo` (2026 changelog); the plugin reads only `id`, `is_bot` and `username`, assumed to
   still be present.
7. A JSON number `chat_id` for numeric ids and a string for `@username` are both accepted.
8. Flood limits (about one message per second per chat, 20 per minute per group, 30 per second overall) come from the
   Bot FAQ, not the API reference; the plugin relies only on 429 answers, not on its own counters.
9. The sample answers in the tests are shaped from the documented objects; Telegram's reference publishes no full sample
   bodies, so the `description` texts are the commonly returned ones.

## Layout

See [rules/plugin.md](rules/plugin.md). `src/` holds the plugin in `Domain/`, `Application/` and `Infrastructure/`;
`tests/` mirrors it, with `StubHttpServer` answering Bot API envelopes.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mock-ups of this plugin's own Hostpanel screens with generic example data.

## Brand assets

The plugin icon (`src/Innovayse.Hostpanel.Plugins.Telegram/assets/icon.png`), the cover and the screenshots show the
official Telegram logo, unaltered: `Logo.png` in the logo archive Telegram links from its press page (<https://telegram.org/press>, "Telegram logos"), 1000 by 1000 pixels, <https://telegram.org/file/464001088/1/bI7AJLo7oX4.287931.zip/374fe3b0a59dc60005>.
The icon is that file byte for byte, and the design sources in `design/` embed the same bytes inside a tile that only
sets position and size. `BrandAssetsTests` pins the SHA-256 of the file and checks the embedded copies and the WebP
limits. Telegram name and logo belong to Telegram FZ-LLC; they are used here only to identify the service this plugin connects to and are not licensed under
this repository's license.

## Building and releasing

Build and test in a container (see [rules/testing.md](rules/testing.md)). CI (`.github/workflows/ci.yml`) builds with
warnings as errors, runs the tests and stages the package. A version tag `vX.Y.Z` runs `release.yml`, which signs the
package in the protected `release` environment and uploads it to the marketplace (see
[rules/plugin.md](rules/plugin.md#signing-and-release)).
