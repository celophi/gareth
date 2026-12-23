# Gareth

[![Tests and coverage](https://github.com/celophi/gareth/actions/workflows/coverage.yml/badge.svg?branch=master)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Line coverage](https://github.com/celophi/gareth/raw/badges/line-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Branch coverage](https://github.com/celophi/gareth/raw/badges/branch-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)

Gareth is an open source server implementation for the mobile game *Echoes of Mana*, whose official servers have shut
down. The project is in the early stages of development and is experimental.

<p align="center">
  <img src="docs/images/banner.png" alt="Gareth: open source Echoes of Mana server project" width="100%">
</p>

**Gareth is a work in progress, and exists as a proof of concept.** It shows that the client can be brought back: a new
player can get through the tutorial and into the first story battles. Many of the game's features are not available yet,
and some that are there are incomplete or broken. Expect rough edges, and don't expect the full game.

The project includes:

- **a game server**, which answers the client and hosts the game's assets;
- **a dashboard**, which shows the server's status and traffic, the accounts and recent requests, and sets the date the
  game shows;
- **command line tools**, which prepare the server's data and patch the client, using your own copy of the game.

> Gareth is a fan project. It is not affiliated with or endorsed by Square Enix or Wright Flyer Studios. It does not
> include any of the game's files, and you need your own copy of the game to use it. See
> [Legal](#legal).

**Fun fact:** Gareth is the internal name the game's developers gave *Echoes of Mana*. It shows up as a prefix throughout
the game's own code, in libraries such as `Gareth.Master.dll` and `Gareth.Sound.dll`.

## What is supported

| | Today | Planned |
| --- | --- | --- |
| **Client** | Android, version 1.13.1 (7542) | iOS |
| **Language** | English | |
| **Hosting** | Your own computer or a rented server, with Docker, on a domain of your own with HTTPS, or over plain HTTP | |

## Project status

### Limited Support

These have been played on a phone: the story from the opening to the end of chapter 3, and parts of chapters 4 to 6
(as far as 6-11, which opens the abyss):

- the opening and the tutorials;
- the home screen;
- summons paid with spirit crystals (gems) or tickets, at the prices the game shows (the first ×10 at half price, and
  step-ups), including characters the player already has, which give another copy;
- parties, co-op parties and the support party, and the *Recommended* button, which fills a party with the strongest
  allies of the chosen element;
- story scenes and story battles, with their results screens;
- treasure chests and battle items;
- equipment: pieces drop from quests, and players can wear, lock, upgrade, sell and reset them (a reset costs hammers,
  which some quests drop, and lucre);
- weapons: allies can change to another weapon they are allowed to use, swap one with another ally, and be locked;
- mana boards, unlocked with crystals;
- enemy drops, paid when the battle is won (tried in the *Item Dungeon* of the *Training* tab);
- the beginner login bonus, whose first day gives a ticket for a harvest of 4★ characters, and the everyday login bonus;
- character levels: allies start at level 1, gain experience in battle, and can be levelled with Experience Tomes and
  strengthened with Stat Serums;
- the Lucre Shop and the traders;
- spirit crystals in place of missing mana board crystals;
- the gift box, which gets the characters and memory gems that don't fit in a full box, and buying more ally slots;
- player rank, which grows with each quest won, and quest missions (clear rank, allies fainting, no revives), which
  pay their spirit crystals;
- reviving a fallen party with spirit crystals, as many times as the quest allows;
- memory gems: each story episode gives its gem, and players can equip, level up, limit break and sell them;
- character growth: limit breaking with copies or material allies, evolving to the next star, awakening with Awaken
  Orbs, and selling allies;
- missions: the daily, regular and special lists, the beginner bingo cards with their lines, mission points and
  mission levels, and the titles and equipment that missions give;
- stamina: quests cost it (half during the game's campaigns), it comes back over time up to a cap that grows with the
  player's rank, and it can be refilled with AP Fillers or spirit crystals. Operators can turn the cost off
  (`GARETH_CHARGE_STAMINA`, see [configuration](docs/configuration.md));
- Twillwool Tower, with the Spell Shards paid every 10 floors;
- the Gingham Riftspire (the abyss): two tries a day and more bought with spirit crystals, two uses of each ally a run,
  retreating, going on from the stage where a lost try ended, and the checkpoint every 10 floors with its Miasma Skein.;
- ranked events, played again by setting the game's date back on the dashboard, without a restart (see
  [old events](docs/tools.md#old-events)): the
  ranked party of three, scores (a battle that runs out of time still scores), the rankings with the players just
  above and below, reporting a player, and the rank rewards, which arrive in the gift box once the results are out;
- quests that can only be played a few times a day or a week;
- events, played by setting the game's date back on the dashboard: story events, treasure rushes, boss rushes, gift
  quests, challenges and the gear dungeons. Event points are paid, with the bonus for the clear rank and for the
  event's bonus allies, and can be spent at the event's EP Trader. The co-op events' screens open, but their quests
  need co-op play (below);
- link levels (*Character Bonds*): each ally's bond grows as it fights, and its rewards can be collected one by one or
  all at once;
- weapon experience: each kind of weapon gains experience in battle, levels up, and shows on the *Profile* screen;
- the campaign that doubles the drops of the daily *Stat Serum* quests, and the Knitwit Icons that some quests drop;
- the account menu: *Data Transfer* moves a player to another phone with an ID and a password, and *Delete User Data*
  starts a new game on the phone. The old player is kept on the server;
- friends: searching by player ID, the suggested and similarly ranked lists, sending, accepting, rejecting and
  cancelling requests, unfriending, friends' profiles, the badge on the home screen, the friend limit of the player's
  rank, the missions that count friends, and friends as helpers in the quests that allow them (training, events and
  high level quests), each friend once a game day.

Items, lucre, gems and trade points are kept, and items can be sold. The day changes at 4 am in the player's region,
as in the game, once the game is patched by this version of Gareth.

Little beyond that has been tested.

### Power (first pass)

- **Party and helper power.** Gareth estimates power from character level, limit breaks, awakening, Mana Board panels,
  stat serums, memory gems, equipment and matching three-piece sets. It uses the game's master-data stat weights for
  physical and magical attacks. This is a first pass: passive skills, titles, weapon effects and the original server's
  final rounding still need validation, so scores can differ from the original game. We plan to improve the calculation
  as more evidence becomes available.

### Unsupported

- **Event login bonuses.** They run only on their original dates in 2022 and 2023, so none appear today. With the
  game's date set back, three of them appeared and were paid; the others were not seen.
- **One date for everyone.** The game's date applies to the whole server, so every player sees the same events.
- **More tries.** No quest in the game's data sells more tries, so the button does nothing.
- **Some missions.** Missions that count multiplayer, series effects, points earned, or evolving or limit breaking one
  named ally never move.
- **Co-op play.** No co-op rooms can be found or joined. These menus open and say so, without sending the player back
  to the title screen.
- **Boss damage in the abyss.** In testing, the game reported no damage after a lost boss stage, so a boss may start
  again at full health on the next try.
- **Buying gems.** Gems can't be bought; players get them from login bonuses and quests.
- **Security.** The server checks that each request comes from the phone its player signed up on, but the phone works
  out its own quest results, and the server can only check some of them, so players can cheat. Nobody has reviewed
  Gareth's security. Only let people you trust reach your server.

This list covers the known gaps. Features of the game that it doesn't mention may not work either.

## Running a Server

You need:

- the game's APK, and the asset files from a phone that still has the game's last update;
- a computer with Docker and about 20 GB of free space.

Gareth is built for version 1.13.1 and its English data. The tools warn you if yours are different, and let you try
anyway, but that is not supported.

**[Back up the game](docs/getting-started.md#3-back-up-the-game) and store the copy somewhere safe before you go on.**

With the [.NET 10 SDK](https://dotnet.microsoft.com/download) and
[adb](https://developer.android.com/tools/releases/platform-tools), it takes four commands:

```bash
git clone https://github.com/celophi/gareth.git
cd gareth

./gareth backup
./gareth start --address http://203.0.113.7:8900
./gareth patch
./gareth deploy
```

- `backup` copies the game's files off the phone connected to your computer, and checks them.
- `start` builds the server's data from your files and starts the server and the dashboard. `--address` is where phones
  reach the server: your computer's address on your own network, or a domain name such as `https://mana.example.com`
  for the internet.
- `patch` makes a copy of the game that connects to that address.
- `deploy` installs it on the phone connected to your computer.

On Windows, type `.\gareth` in place of `./gareth`. If you would rather not build anything, each
[release](https://github.com/celophi/gareth/releases) has the same commands as a program for Windows, macOS and Linux,
and ready-made Docker images.

The [getting started guide](docs/getting-started.md) covers every step, from copying the game off your phone to playing
over the internet.

## Documentation

- [Getting started](docs/getting-started.md): from your own copy of the game to a phone playing on your server.
- [Tools](docs/tools.md): what each command does, and its options.
- [Configuration](docs/configuration.md): the server's and the dashboard's settings.
- [Glossary](docs/glossary.md): the terms the code uses.
- [Design](docs/design/README.md): how Gareth works on the inside, with diagrams.

## Contributing

Help is welcome, whether that is a bug report, a fix or a missing feature. [CONTRIBUTING.md](CONTRIBUTING.md) explains how
to run Gareth from source, how the code is organised, and the rules it follows.

## Legal

**This project does not host or distribute any copyrighted content from *Echoes of Mana*.** The game, its characters,
artwork, music, text and trademarks belong to Square Enix, Wright Flyer Studios (WFS) and their other owners.

This repository, its releases and its Docker images do **not** include:

- the game's app, in its original form or patched;
- its artwork, models, audio, video, text or other assets;
- its data tables;
- anyone's account or save data.

You must provide the required files from your own legally obtained copy of the game. The tools read those files on your
own computer, and everything they build from them stays there. Don't share the results: the server's data folder and the
patched app both contain the game's copyrighted content.

Never add any of these files to an issue, a pull request or the repository. Git ignores the folders they belong in.

The project's owners do not endorse operating a server illegally. Check the laws in your jurisdiction before you run
one, and read the [warnings about opening it to the internet](docs/getting-started.md#playing-over-the-internet).

## License

Copyright (C) 2026 Christopher Harris (celophi).

Gareth is free software under the [GNU Affero General Public License, version 3](LICENSE). You can use, change and
share it under that license. If you run a changed version for other people, you must offer them its source code. It
comes with no warranty.

Some parts come from other projects: see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
