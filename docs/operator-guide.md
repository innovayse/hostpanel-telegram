# Telegram notifications: operator guide

This page explains how to create the bot the plugin needs, how to configure it, and which events it can send.

## 1. Create the bot

1. In Telegram, open a chat with **@BotFather** and send `/newbot`. Choose a name and a username ending in `bot`.
2. BotFather answers with the **bot token**, such as `123456789:AA...`. The token is a password: anyone who has it controls
   the bot. Never paste it anywhere else. If it leaks, send `/revoke` to BotFather and enter the new token here.
3. Add the bot to each chat that should get staff messages:
   - **A group or supergroup:** add the bot as a member. A bot can post in a group without being an admin.
   - **A channel:** add the bot as an administrator with the right to post messages.
   - **A private chat:** open the bot and press **Start**; a bot cannot write to someone who never started it.
4. Find each chat id. For a public channel, `@channelusername` works. Otherwise use the numeric id: a group or channel id
   starts with `-100`, for example `-1001234567890`. One way to read it is to send a message in the chat and open
   `https://api.telegram.org/bot<token>/getUpdates` in a private browser window, then close it; do not share that address,
   it contains the token.

## 2. Configure the plugin

Open **Integrations**, then **Telegram**, in the admin panel.

| Setting | Required | What to enter |
|---|---|---|
| Bot token | yes | The token from step 1. Stored encrypted, never shown again and never written to a log. |
| Staff chats | yes | The chat ids from step 1, separated by commas. Every staff message goes to each. |
| Staff message | no | The template of a staff message. Default: `{text}` and `{link}` on two lines. |

A template knows three tokens: `{text}` (the message the panel wrote for the event), `{number}` (the order, invoice or
ticket number) and `{link}` (the admin panel link). Nothing else from the order, invoice or ticket reaches a message. The
message is sent as plain text, so `<b>` or `*` are shown as written. The plugin removes the bot token and anything that
looks like a card number before sending, and cuts a message to 4,096 characters, the most Telegram accepts. Link previews
are turned off, so Telegram never opens your admin panel address.

## Which events can be sent

The plugin does not decide which events it sends. In the host admin panel, open the notification channels page, pick
**Telegram** and choose its events: a new order, a paid invoice, an overdue invoice, a new ticket or a ticket reply, a
suspended service, a failed provisioning, a failed domain registration, a contact form message, and the channel test.

Telegram is a staff channel. Client messages are skipped, because the panel knows a client's phone number or e-mail
address, not a Telegram chat, and a bot can only write to people who started it.

## 3. Test it

- **Test Connection** on the Integrations page asks Telegram who the bot is (`getMe`). It sends no message. A wrong or
  revoked token shows as unavailable.
- **Send a test message** with an admin call to the plugin's `POST /test` route. With an empty body it posts to the first
  staff chat; with `{"chatId":"-1001234567890"}` it posts to that chat.

## Delivery rules

- **Once per event.** Each chat gets a message at most once: when the host delivers the same message again, only what was
  not sent before is sent.
- **Rate limits.** When Telegram answers 429 (flood control) it says how many seconds to wait. The plugin waits in the
  call only when that is 5 seconds or less (up to three tries); otherwise it tells the host to retry after that wait.
- **Refused.** A message Telegram refuses for good is marked failed with the reason `telegram_<code>`: `telegram_400` (for
  example a chat that does not exist), `telegram_401` (wrong token) or `telegram_403` (the bot was removed or blocked).
  `chat_migrated` means the group became a supergroup: enter its new `-100...` id.
- **Unknown outcome.** On a server error or a dropped connection Telegram may already have posted the message, so it is
  marked failed with `outcome_unknown` and not sent again.
- **Never blocking.** A slow or failed message never stops the order, payment, ticket or provisioning that raised it.
- **Privacy.** The bot token, Bot API addresses, chat ids and message texts never appear in a log, an error, a reason or
  a response.
