# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

- **Members** of an amateur sports club (first club: H.S.C. De Sittard Condors, a baseball and softball club in
  Sittard) voting on the items of the yearly general members' meeting (ALV). Ages range from young adults to
  elderly members; many are not technical. They vote on their own phone, either at home in the weeks before
  (advance voting) or in the club canteen during the meeting, often seated in a full room with a weak signal.
  Parents may hold several codes and vote for their youth members too.
- **Board members** (volunteers) who prepare the meeting (agenda, member list, codes) on a laptop at home, and on the
  night run it from a laptop or phone: sign members in at the door, open and close each item, add paper votes and
  put results on the projector.
- **The room**: everyone present reads the hall screen on a projector or TV in the canteen, from up to about 15 metres.

## Product Purpose

Voxa lets a club's members vote on the items of a general meeting in advance from home, live in the hall with their
phone, or on paper, and lets the board run that meeting without spreadsheets or counting slips by hand. Success is a
meeting where every member who wants to vote can do so in under a minute, the board never doubts a count, and the
result is on the screen seconds after an item closes.

## Positioning

A small, self-hosted voting tool made for one club's yearly ALV, not a general survey or e-voting platform: codes per
member, votes stored only as counters, advance, phone and paper votes counted together, and a hall screen for the room.

## Operating Context

- One installation per club; club name, colours (primary, secondary), heading and body font, logo, language (nl/en)
  and statute rules are settings, so every screen is themed per club.
- Surfaces: voter pages (`/`, agenda, vote, privacy), board pages (`/admin`: meetings, prepare, live, after, settings),
  hall screen (`/hall/<id>`, also framed per item in PowerPoint's Web Viewer).
- The meeting night runs in a canteen: projector in a lit room, members on cheap and expensive phones alike.
- Voting codes reach members by e-mail (Mailgun), on a paper slip, or at the door.

## Capabilities and Constraints

- Vue 3 + Vuetify 4 PWA, Dutch and English (vue-i18n), served from its own nginx image; ASP.NET Core API.
- Loading states use skeletons; texts are practical: they state the next step, no selling and no emphasis on secrecy
  outside the privacy page.
- The QR code on the hall screen must stay scannable (dark on light).
- Club colours come from settings and must stay readable (contrast guard in `services/theme.ts`).

## Brand Commitments

- Each club's own identity (logo, colours, fonts) leads; Voxa itself stays in the background (credit footer only).
- Sittard Condors: navy `#231E5B`, light blue `#62CDF6`, Oswald headings, Hind body text.

## Evidence on Hand

- Logo and club preset: `clubs/sittard-condors-logo.png`, `clubs/sittard-condors.json`.
- No real meeting results, member names or turnout numbers may be shown outside a real meeting; demo data is
  labelled as a trial ("Proef-ALV").

## Product Principles

1. A member must never wonder whether their vote counted.
2. The board must be able to run the night from one screen without hunting for the next action.
3. The room sees the same truth as the board, at the same moment, readable from the back.
4. The club's identity, not the tool's, is what people see.

## Accessibility & Inclusion

WCAG 2.2 AA: older members, large text settings, outdoor and canteen light, one-handed phone use.
