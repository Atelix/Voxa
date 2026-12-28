# Voxa: digital voting for a members' meeting

Voxa lets a club's members vote on the items of a general meeting: in advance from home, live in the hall with their
phone, or on paper. Votes are secret by design. One installation serves one club; the club's name, branding, mail
sender and statute rules are settings in the app, so the same code runs for every club.

## How a year goes

1. **Switch it on** a few weeks before the meeting (deploy, or start the server again).
2. **Settings** (`/admin/settings`): club name, language ([languages.md](languages.md)), colours, fonts, logo,
   mail sender, advance-voting term, the article of the statutes, how minors vote, and how many proxies one member
   may hold. Import a preset such as
   [`clubs/sittard-condors.json`](../clubs/sittard-condors.json) with **Instellingen importeren**, save, and upload
   its logo ([`clubs/sittard-condors-logo.png`](../clubs/sittard-condors-logo.png)).
3. **Meeting** (`/admin`): create it, or copy last year's (the date moves a year ahead and the year in the name goes
   up). Add the agenda items: proposals (for/against/abstain, absolute or two-thirds majority) and elections
   (candidates and seats; a blank option is added). Per item choose whether advance voting is allowed.
4. **Voters**: upload the member list as CSV. Suspended members drop out;
   minors are left out, vote themselves, or get their code through a parent, as the settings say.
   Record written proxies here: a member who cannot come votes through another member
   ([Voting by proxy](#voting-by-proxy)).
5. **Codes**: send a test mail to yourself, then send the codes. Members without an email address get a printed code
   (**Papieren codes**). Voters who share an address, such as a parent of several youth members, get one mail with a
   code per member and one link that opens the voting page with all of those codes.
   With Mailgun webhooks set up ([Delivery confirmation](#delivery-confirmation)) the member list shows per member
   whether the mail arrived. A member who lost their code, or whose mail bounced, gets a new one with **Nieuwe code**
   (or **Opnieuw**): by mail, to a corrected address if needed, or on paper. The old code stops working
   ([Resetting a code](#resetting-a-code)).
   To give codes only to the members who come, skip sending and sign members in at the door instead
   ([Signing in at the door](#signing-in-at-the-door)).
6. **Meeting night** (`/admin/meeting/<id>/live`): open the hall screen (`/hall/<id>`) on the projector; it shows
   the QR code to the voting page. Open an item, let people vote, close it. Only then the result appears; add paper
   votes on the result page and show it on the hall screen.
   Each item also has its own hall screen (`/hall/<id>/item/<item id>`, **Link naar zaalscherm kopiëren** in the
   item's menu) for its slide in the meeting's presentation, for example with PowerPoint's Web Viewer add-in. It shows
   the item, its count while open and its result once the board has shown that on the hall screen. Only the hall
   screens may be framed by other sites.
7. **Archive** the meeting: voting ends, codes and the voter list are wiped, results stay.
8. **Export** the results (**Instellingen → Uitslagen exporteren**), then **Alles wissen** (type `WISSEN`) and
   switch the server off until next year.

## Secrecy and privacy

- A code is 12 random characters (`XXXX-XXXX-XXXX`, 60 bits, no look-alike characters). The database stores only its
  HMAC-SHA256 hash with the server's `Codes:Pepper`; the readable code exists only in memory while its mail is sent
  or its slip is shown.
- Like a password, each member's record points to the hash of their code, so the board can reset a lost code
  ([Resetting a code](#resetting-a-code)). The database therefore knows which member holds which code and on which
  items that code voted (the "used" marks), but never what it voted: votes are counters only. The member list shows
  per member on which items they voted (like an attendance list), never the choice; the board never sees codes.
- Every code is the vote of one member, also when one person holds several (a parent voting for their children, or
  a member who holds a proxy). The voting page can hold several codes: a vote goes out once per selected code, all
  selected by default, and the voter can untick a code to vote differently for that member. The codes stay in the
  browser tab; the server gets each vote as a separate request and does not learn which codes were used together.
- A vote raises counters (ballots per item and channel, choices per option and channel) and marks the code as used
  for that item, in one transaction. There is no row per vote, no timestamp and no code next to a choice, so the
  board cannot tell who voted what. See [Remaining risk](#remaining-risk-timing) for someone who watches the live
  database while people vote.
- While an item is open, the board and the hall screen see only the number of ballots. Results are visible after the
  item is closed.
- The code travels in the request body and in the URL fragment of the mail link (`#code=...`), which browsers never
  send to a server, so it does not end up in access logs.
- Wrong codes are rate limited: 60 per network address per 10 minutes (a whole hall can share one address). An IPv6
  client counts as its /64, and its /48 allows twice as many, so moving around its own network does not help. An
  attempt counts before the code is looked up, so parallel requests get no extra tries. With 500 codes out, even a
  million guesses an hour for two weeks finds a code with a chance of about one in a million.
- The board login allows 5 wrong passwords per address and 100 from all addresses together per 10 minutes; the
  password must be at least 16 characters. Paper codes are only made for members without an email address who have
  no code yet, and a reset replaces a code instead of adding one, so there is never more than one code per member.
- Delivery confirmation is kept per voter (by address): the mail carries a random reference that comes back in the
  provider's events, and only the latest state is stored. It is deleted with the voter list.
- Archiving deletes the codes and the voter list. **Alles wissen** deletes everything except the settings.
- Mailgun keeps its own logs of sent mails (recipient, subject, delivery) for its retention period; open and click
  tracking is switched off. Mailgun can also keep the message itself, including the code, for a few days, so it
  sees which code went to which address. Limit access to the Mailgun account accordingly; without the database it
  still cannot see any votes.

## Server settings

Set these as environment variables (in `.env.api` next to `docker-compose-production.yml`, see
[`.env.api.example`](../.env.api.example)). Outside Development the API refuses to start without the required ones.

| Setting | Required | What it is |
| --- | --- | --- |
| `ConnectionString` | yes | PostgreSQL; set by the compose file. |
| `Admin__Password` | yes | The board's shared password. |
| `Codes__Pepper` | yes | Secret for hashing codes. Generate with `openssl rand -hex 32`; keep it for the life of a meeting. |
| `App__PublicUrl` | yes for mail | The app's public address, used for the link in the code mail. |
| `Mail__Mode` | yes | `Mailgun`, or `Outbox` for a trial: nothing leaves the server. Development defaults to `Outbox`. |
| `Mail__Mailgun__Domain`, `Mail__Mailgun__ApiKey` | with Mailgun | Sending domain and API key. `Mail__Mailgun__BaseUrl` defaults to the EU region. |
| `Mail__Mailgun__WebhookSigningKey` | no | Mailgun's HTTP webhook signing key. With it the board sees whether each code mail arrived; see [Delivery confirmation](#delivery-confirmation). |
| `Mail__RedirectTo` | no | Sends every mail to this address instead, for a dress rehearsal. |
| `ErrorWebhook__Url`, `ErrorWebhook__SigningKey` | no | Where error logs go, such as an n8n webhook; see [Error logs](#error-logs). |

The sender address in the club settings must belong to the Mailgun domain.

For rate limiting the API takes the client address that Traefik writes into `X-Forwarded-For`. Traefik trusts no
forwarded headers from clients, so nobody can choose their own address. Headers a client can set itself, such as a
device id, are not used.

## Error logs

Outside Development the API also posts every error log to `ErrorWebhook__Url` (HTTPS only), for example an n8n
webhook, in the same JSON shape as Keeva's error logs: `TimeUtc`, `ServerDomain` (the host of `App__PublicUrl`),
`Level`, `Category`, `EventId`, `EventName`, `Message` and `Exception`. The console log stays as it is. Each request
carries `X-Voxa-Timestamp` (Unix seconds) and `X-Voxa-Signature: sha256=<hex>`, the HMAC-SHA256 of
`{timestamp}.{body}` with `ErrorWebhook__SigningKey`; the receiver recomputes it, compares in constant time and
refuses old timestamps. Voting codes, email addresses, phone numbers, IP addresses and tokens are removed from the
message and exception first, and the same error is sent at most once a minute. The API does not start when a URL is
set without a signing key.

The PWA sends errors it catches in the browser to `POST /api/client-errors`, which logs them under the category
`Voxa.PWA` with the route pattern (never the address), the app version, the browser's name and whether the board was
signed in. Failed API calls are not reported, because the API logs its own errors. Each client may send 30 reports
in ten minutes.

## Delivery confirmation

Mailgun reports for every mail whether the receiving server accepted it. Voxa takes those reports at
`POST /api/mail/mailgun` and shows them in the member list: **sent** (no report yet), **delayed** (refused for now;
Mailgun tries again for some hours), **delivered** (accepted by the member's mail server) or **did not arrive** (a
bounce, an unknown address or a refused message, with the reason).

- Every event must carry Mailgun's signature (HMAC-SHA256 with the webhook signing key); others get 403. Without
  `Mail__Mailgun__WebhookSigningKey` every event is refused and the list only says that the code was sent.
- An event finds its mail through the `v:voxa-mail` variable that goes out with every code mail: a random reference
  for that mail, renewed when it is sent again. Test mails have none, and events for unknown mails get 200 and are
  ignored, so Mailgun does not retry them.
- A state only moves forward (sent, delayed, then delivered or did not arrive), so an event that comes twice or late
  changes nothing. A replayed genuine event is therefore harmless.
- Opens are not tracked: open tracking stays off, because it would tell the board who read the mail and adds a
  tracking pixel to it.
- **Opnieuw** on a member whose mail did not arrive resets the codes of everyone in that mail (a shared address)
  and sends them one new mail, to the address on the list or a corrected one; see
  [Resetting a code](#resetting-a-code).
- In the test mailbox every code mail counts as delivered at once.

### Setting it up in Mailgun

1. In Mailgun, open **Send → Sending → Webhooks** for the sending domain (the EU region if Voxa uses
   `api.eu.mailgun.net`).
2. Add a webhook with URL `https://<the Voxa host>/api/mail/mailgun` for each of these events: **Delivered
   messages**, **Permanent failure** and **Temporary failure**. Leave opens, clicks, complaints and unsubscribes off.
3. Copy the **HTTP webhook signing key** from the same page (it is not the API key) into
   `Mail__Mailgun__WebhookSigningKey` in `.env.api`, and restart the API.
4. Use **Test webhook** in Mailgun: Voxa answers 200 (the test mail is unknown to Voxa, so nothing changes). A 403
   means the signing key does not match.
5. Send the codes. Within minutes the member list shows which mails were delivered. (A test mail from the meeting
   page has no reference, so it shows up only in Mailgun's logs.)

## Resetting a code

**Nieuwe code** next to a member in the member list replaces their code, like a password reset: by mail (to the
address on the list or a corrected one) or on paper (shown once, to print or hand over at the desk).

- The stored hash is replaced, so the old code stops working at once, also in a voting page that still has it open.
- The items the old code voted on stay voted for the new one, so a reset never gives a second vote.
- Only this member's code changes; others at the same address keep theirs. After a bounced mail (**Opnieuw**)
  everyone in that mail gets a new code, in one new mail.
- Every reset counts on the meeting. The member list and every result page show the number, so a reset cannot go
  unnoticed. Resets do not change the number of codes issued (the turnout's base).
- A reset could be misused by a board member to take over someone's vote: the new code works and the member's own
  code no longer does. The member notices when their code is refused; check identity before handing out a paper
  code, and compare the reset count with the resets you know of.

### Remaining risk: timing

Because the database knows which member holds which code, a vote by that code is linked to a member in time: the
code's "used" mark for an item and the counter it raised are written in the same transaction. Someone with direct
access to the running database (a server administrator, or anyone with its write-ahead log or a backup taken while
an item is open) could watch the counters change vote by vote and see which member's code was marked used at the
same moment, and so learn how that member voted. Before codes were linked to members the same observation showed
only an anonymous code. The board sees who voted on an item, but never codes and never the split of an open item,
so it cannot make this observation from its screens. To keep the risk small: limit access to the server and
database, do not keep database backups or log archives from voting periods, and archive the meeting soon after it
ends (archiving deletes the codes and the links).

## Signing in at the door

**Aanmelden aan de deur** (step 6 on the meeting page) lets the board give codes only to the members who are
present, while the whole member list is imported. Search a member by name and tap **Aanmelden**:

- A member without a code gets one now: by mail (to the address on the list or a corrected one, only this member's
  code even when others share the address) or shown once as a QR code and slip. The QR code opens the voting page
  with the code filled in, like the link in the mail.
- Under the slip, **Printer** picks how **Afdrukken** prints it: on an ordinary printer (A4), or as a voting slip on a
  till-receipt printer of 80 mm or 58/50 mm. The receipt slip shows the club, meeting and date, the member's code
  and QR code, and the items still to vote on; the page is as long as the slip, so the printer cuts right under it.
  The choice is kept on that device.
- Others on the same address who are not yet present (such as a parent's other youth members) are listed under
  **Ook aanmelden op hetzelfde adres**, ticked, and signed in together. On paper their codes share one slip with one
  QR code that opens the voting page with all of them, like the mail link for a shared address.
- If the mail is slow, or the member does not have that mailbox on their phone, **Toon als QR-code** replaces the
  mailed code with one shown on the screen (a normal reset: the mailed code stops working and the reset is counted).
- A member who already has a code (mailed beforehand) is only marked present; no second code is made.
- If the provider refuses the mail, the member is not signed in and gets no code; give one on paper instead.
- The member list marks who is present and counts them. Presence is a yes/no, deleted with the list
  when the meeting is archived. The turnout's base is the number of codes issued, so with sign-in only that is the
  number of members present who got a code. Advance voting needs codes beforehand, so turn it off for such a meeting.
- There is no sign-out: a member who leaves early keeps their code.

## Voting by proxy

A member who cannot come can authorise another member in writing to vote for them (volmacht). The board checks the
written proxy and records it with the proxy button next to the member in the member list, choosing the member who
votes for them (the holder).

- The member's code goes to the holder: in the holder's code mail, as **Stemcode voor ... (volmacht)** next to their
  own, or when the holder signs in at the door (by mail or on the same slip). The voting page holds both codes, like a
  parent's codes for youth members, and the holder can untick one to vote differently.
- The member cannot vote themselves while the proxy stands: they get no code of their own and cannot sign in at the
  door. To let them vote again, take the proxy back.
- A member who already has a code when the proxy is recorded (or taken back) gets it replaced, like a reset: the new
  code goes to whoever votes now, by mail or on paper, the old one stops working, and items already voted on stay
  voted. The reset is counted.
- **Volmachten per lid** in the settings (Rules from the statutes) limits how many members one holder may vote for;
  0 switches proxy voting off. A vote is passed on once only: a member who gave a proxy cannot hold one, and a holder
  cannot give their own vote away.
- Members without an address whose holder has no address either get a paper slip named "member (volmacht: holder)".
- Proxies are deleted with the voter list when the meeting is archived. The turnout's base stays the number of codes
  issued; a vote by proxy counts as one vote of the member who gave it.

## Trial mode

With `Mail__Mode=Outbox` (the default in Development) no mail is sent. The board gets a **Testmailbox**
with every mail the app would have sent, and **Proefvergadering maken** creates a meeting three days ahead with four
items, nine test members at `example.org` (two minors via the same parent, one without email, one suspended) and sends their
codes to the test mailbox. Open a mail there and use **Stemlink openen** to vote as that member.

Locally:

```bash
dotnet ef database update --project Voxa --startup-project Voxa.WebApi
dotnet run --project Voxa.WebApi          # board password in Development: bestuur
pnpm --dir Voxa.PWA dev                    # http://localhost:3000, board at /admin
```

## Member list

Upload the list as CSV: a header row, separated by `;`, `,` or tab, quotes allowed. Columns (Dutch or English names):

| Column | Names accepted |
| --- | --- |
| Name | `naam`, or `voornaam` + `tussenvoegsel` + `achternaam` |
| Email | `email`, `e-mail`, `e-mailadres` |
| Birth date | `geboortedatum` (`2010-05-31`, `31-05-2010`, `31/05/2010`) |
| Status | `status` or `geschorst` (`geschorst`, `ja`, `1` mean suspended) |
| Parent | `naam ouder`, `e-mail ouder` |

The list can be replaced until the first code is sent. After that a CSV is refused: add members one by one and press
**Codes versturen** again to mail the new voters.

## Results

- **Proposal**: valid votes are for + against (abstentions do not count). Adopted with more than half, or at least two
  thirds where the item says so.
- **Election**: valid ballots are all ballots minus blank ones. A candidate needs more than half of the valid ballots;
  the seats go to the candidates with a majority and the most votes. A tie on the last seat elects none of the tied
  (**Staking van stemmen**); too few majorities means a new round (create a new item for it).
