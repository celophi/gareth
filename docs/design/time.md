# Time

A lot of the game runs on the clock. Stamina refills, missions reset every day, and events open and close on set dates.
The game's events all ended years ago, so Gareth also lets you wind the clock back to when they were running. This page
explains how all of that fits together.

## Game days

A game day doesn't start at midnight. It starts at 4:00 in the morning, in the player's region:

| Region | Time zone | New day starts at |
|---|---|---|
| `us` | UTC−8 | 12:00 UTC |
| `eu` | UTC | 04:00 UTC |
| `ap` | UTC+9 | 19:00 UTC (the day before) |

So a player in the US who plays at 3:00 in the morning is still on yesterday. The phone tells Gareth which region it's
in, and Gareth remembers it on the player.

When a new game day starts, these reset:

- daily missions, and the login bonus is ready to collect again;
- how many times you've refilled stamina with gems or items;
- daily summons;
- abyss tries;
- which friends you've used as a helper.

Shop exchanges and some quests have their own limits that reset daily, weekly or monthly. Those use the same 4:00 day
change too.

Gareth doesn't run anything at 4:00. There's no timer going off. Each of these just remembers when it was last used,
and when you come back Gareth checks whether that was on an earlier game day. If it was, it starts fresh.

## Setting the game date back

The game's events had real dates, and they're long gone. To play one again you can set the game date back from the
dashboard, either to a date you pick or straight to when an event was running.

Gareth only ever moves the date in whole weeks. That way Monday is still Monday, and anything that happens on a certain
day of the week still lines up. The real time is always what's stored in the database. Gareth just moves times back by
the shift whenever it sends one to the phone, and forward again when the phone sends one back.

```mermaid
flowchart LR
    real["Real time<br/>22 Dec 2026"] -- "set back 260 weeks" --> shown["What the phone sees<br/>28 Dec 2021"]
```

### Replaying the original year

A new server doesn't show today's date. It replays the game's original year: it starts in the first week after the launch
in April 2022 and moves on a day at a time, like any other date that's been set back. The only extra thing it remembers
is that it's replaying.

There's no timer for the end either. Each time a request comes in, Gareth checks whether the date it shows has reached
15 May 2023, the day the game closed. If it has, Gareth goes back to the launch and saves that. To a phone it looks the
same as you changing the date.

A server that already had players before this existed keeps showing the date it did, so an update never moves anyone's
date by surprise.

### Changing the date while people are playing

The phone keeps its own copy of the game clock, set from Gareth's answers, and puts the time in every request it
signs. When you change the date, the phone's next request still has a time from the old date, because it hasn't heard
about the change yet. If Gareth just went along with it, the game would jump to a new date in the middle of a screen,
with events and missions that don't match anymore.

So Gareth remembers the last few dates it was set to. When a request comes in, it works out which one the phone is on
by checking which one makes the request's time line up with now. If it's an old one, the phone gets sent back to the
title screen to start again on the new date.

```mermaid
sequenceDiagram
    participant Phone
    participant Gareth

    Note over Phone,Gareth: The phone signed in on the old date
    Note over Gareth: The operator sets a new date
    Phone->>Gareth: home/update (time from the old date)
    Note over Gareth: Signature checks out on the old date,<br/>but that's not the current one
    Gareth-->>Phone: GameDateChanged
    Note over Phone: Shows an error and goes back to the title
    Phone->>Gareth: title/start
    Note over Gareth: Signing in is always allowed,<br/>and it switches to the new date
    Gareth-->>Phone: the new date
```

There are two exceptions:

- **Signing in** (`title/start`) always works, and that's how the phone moves to the new date.
- **Finishing a battle** is let through on the old date, so nobody loses a battle they've already played because of a
  change they didn't make. That covers finishing, continuing or giving up on a quest, reporting an event battle, and
  giving up in the abyss.

Gareth keeps the last 8 dates. A request from a phone on anything older than that is refused like any other stale
request.

## The other clocks

A few other things in Gareth are on a timer. Most of these are about [signing in](sign-in.md).

| What | How long | Why |
|---|---|---|
| A request's time | 5 minutes either way | A request with a time too far from now is refused, so an old one can't be reused later. |
| Remembering requests | 5 minutes | Gareth remembers every request it's seen for 5 minutes, so the same one can't be sent twice in that time. |
| Data transfer | 30 minutes | After the new phone enters the right code and password, it has 30 minutes to finish moving over. |
| Wrong transfer passwords | 5 tries | After 5 wrong passwords the code stops working, until the old phone sets a new password. |
| Requests | 600 a minute | Per address. Way more than anyone playing needs. |
| New accounts | 10 an hour | Per address, to stop someone filling the database with empty players. |

The first two work together. A request older than 5 minutes is refused because of its time, and anything newer than
that, Gareth still remembers. So there's no gap where an old request could be sent again.
