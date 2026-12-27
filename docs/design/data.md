# Data

Gareth keeps two kinds of data. The game's own data, like characters, quests and drop tables, comes from the files in
`data/server` and never changes while the server runs. Everything that does change, like players and friends, lives in
MongoDB. This page is about the MongoDB side.

## What's in the database

| Collection | What's in it |
|---|---|
| `accounts` | One per device. The device's uuid, its public key and the account number it was given. |
| `players` | One per player. Everything about their game: characters, weapons, items, quest progress, missions and so on. |
| `counters` | Just one document, `accountNumber`, which hands out the next account number. |
| `settings` | The game date, if you've set it back from the dashboard. See [Time](time.md). |
| `transfers` | Data transfer codes, one per player who's made one. |
| `friendships` | Friend applications and friends, one document for each pair of players. |
| `coopRooms` | Co-op rooms: who hosts, who's in, the room number and when the host last checked in. |
| `notices` | The notices you write on the dashboard, with when each one starts and ends. See [Notices](../notices.md). |
| `noticeImages` | The pictures uploaded for notices, one document each. Deleting a notice deletes its pictures too, and saving one deletes those its text no longer shows. |
| `receivedRequests` | Signatures of recent requests, so the same request can't be sent twice. MongoDB clears them out on its own after about 5 minutes. |

Accounts, players and transfers all use the account number as their `_id`, so it's easy to find everything that
belongs to one player. Account numbers start at 1, and the game sees them a bit differently: the user id is the
account number plus 1,000,000. The [glossary](../glossary.md) has all the ids.

## How a player is put together

A player is one big document in MongoDB, but in the code it's split into parts. Think of a backpack with lots of
pockets. Each pocket looks after its own stuff and knows its own rules, but you always pick up the whole backpack.

```mermaid
flowchart LR
    player(("Player"))
    player --- progress["TutorialLog<br/>QuestLog<br/>MissionLog<br/>AbyssLog<br/>RankingLog"]
    player --- stuff["Wallet<br/>Armory<br/>MemoryGemCase<br/>GiftBox"]
    player --- team["Roster<br/>PartyBook<br/>LinkLevelBook<br/>WeaponLevelBook<br/>Invitation"]
    player --- daily["StaminaBars<br/>LoginBonusCalendar<br/>LotteryBook<br/>ExchangeLedger<br/>TicketBook<br/>HelperLog"]
```

Here's what each part looks after:

- **TutorialLog**: which tutorial steps are done.
- **Wallet**: gems, gold and the other currencies, and the gems spent in the last three months for the usage log.
- **Armory**: weapons and equipment.
- **Roster**: the characters you own, their levels and mana boards.
- **PartyBook**: your parties, and the party friends see when they pick you as a helper.
- **QuestLog**: cleared quests, and the battle you're in right now, with enough of it to pick it back up if the app
  closes mid-fight.
- **StaminaBars**: stamina, and how many times you've refilled it today.
- **GiftBox**: gifts waiting to be collected.
- **LotteryBook**: summons, and the free or limited draws you've used.
- **ExchangeLedger**: what you've bought in the exchange shops.
- **LoginBonusCalendar**: which login bonus days you've collected.
- **MemoryGemCase**: memory gems.
- **MissionLog**: mission progress and rewards.
- **AbyssLog**: the abyss and its tries.
- **TicketBook**: episode tickets.
- **RankingLog**: ranked event scores.
- **LinkLevelBook** and **WeaponLevelBook**: link levels and weapon levels.
- **HelperLog**: which friends you've used as a helper today.
- **Invitation**: whose invite code you entered, and the invite rewards you've been sent.

The player is the only thing the services load and save. A service never reaches into a part on its own, it asks the
player to do something and the player passes it on to the right part. That keeps the rules in one place. For example
"you can only use each friend as a helper once a day" lives in `HelperLog`, and nowhere else needs to know.

## Saving a player

Every change goes the same way: load the player, change it, save it.

Each player has a `version` that goes up by one every time it's saved. When Gareth saves, it only writes if the version
is still the one it loaded. If something else saved in the meantime, nothing is written, and Gareth starts again from
the top with a fresh copy. After three tries it gives up.

```mermaid
sequenceDiagram
    participant Service
    participant MongoDB

    Service->>MongoDB: load player 5
    MongoDB-->>Service: player 5, version 41
    Note over Service: change the player
    Service->>MongoDB: save player 5, only if version is still 41
    alt nobody else saved
        MongoDB-->>Service: saved, now version 42
    else someone else got there first
        MongoDB-->>Service: nothing saved
        Note over Service: load again and redo the change (up to 3 tries)
    end
```

This shouldn't happen much in practice, because Gareth already only lets one request per player run at a time (see
[Requests](requests.md)). The version check is the safety net in case two saves ever do overlap, so one can't quietly
wipe out the other.

If a request didn't actually change anything, Gareth doesn't save at all. Opening the home screen is the common one.
The first visit of a new game day saves, because it counts your login for missions, but after that it's just a read.

Co-op rooms, transfer codes and the game date have a version too, and are saved the same way. They need it more than
players do, because different people change them at the same moment: two guests can join one room together. A room gets
up to ten tries instead of three, enough for everyone to join at once. The build refuses a save that skips the check
([BSP0030](../coding-rules.md#bsp0030)).

## Reading less

Some screens need a little bit of a lot of players. The friend list wants a name, rank, title and favourite character for
every friend, not their whole inventory. For those Gareth asks MongoDB for just the fields it needs, and gets back a small
"card" instead of a whole player. Helpers work the same way: the helper list reads only the helper log, not your
entire save. Invites too: the invite screen reads only the cleared chapters of the players who entered your code.

These reads never change anything, so they skip the load, change and save dance completely.

## Friends

Friendships don't live inside the player, because they belong to two players at once. Each one is its own document in
`friendships`, with who applied, who they applied to, and when.

```mermaid
stateDiagram-v2
    [*] --> Applied: send a request
    Applied --> Friends: accepted
    Applied --> [*]: denied, or cancelled
    Friends --> [*]: unfriended
```

There are only two states: applied, and friends. Denying, cancelling and unfriending all just delete the document. Each
document has a `pair` field made from both account numbers, and MongoDB won't allow two documents with the same pair.
So two players can never end up with two requests to each other, even if they both tap at the same moment.

Players who've left are taken out of the way. When someone deletes their data on the title screen, all their
friendships go too. Friend lists and suggestions also only show players who still have an account, and suggestions
skip players who haven't picked a name yet.

## Co-op rooms

A co-op room belongs to up to three players, so like a friendship it's its own document, in `coopRooms`. The battle
itself goes through Photon, not Gareth, so a room is mostly a noticeboard: the room number, the host's card, the
guests, who was removed, and the settings the host picked.

```mermaid
stateDiagram-v2
    [*] --> Open: host opens it
    Open --> Play: host starts the battle
    Open --> Closed: host leaves, or opens another
    Play --> Closed: host leaves, or opens another
    Closed --> [*]: a day later
```

The host does most of the changing. Its game sends the whole room every 10 seconds, with the guests it sees in Photon,
and Gareth keeps it, apart from the host's own number. Joining is the one other change: Gareth checks the player may
join and adds them as the last guest, because the joining game reads itself from the end of that list.

Each room number is unique, which MongoDB enforces. A new room draws a random number and tries again if it's taken. A
room whose host hasn't checked in for a minute counts as gone, and rooms are deleted a day after their last check-in.

A co-op battle is saved on the player like any other, with the room's id. It can't be picked back up after the game
closes, since the other players have moved on.

## Deleting a player

Gareth never actually deletes a player document. *Delete User Data* moves the device to a new account number and
removes the old account's transfer code and friendships. The old player stays in `players`, but with no account
pointing at it, nobody can sign in as them again. [Signing in](sign-in.md#deleting-your-data) has the full flow.

## Backups

Everything worth keeping is in MongoDB, so backing up the database backs up the whole server.
[`./gareth dump`](../tools.md#dump) does it while the server runs.
