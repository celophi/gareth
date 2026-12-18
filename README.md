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
- **a dashboard**, which shows the server's status, accounts and recent requests;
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
| **Hosting** | Your own computer or a rented server, with Docker, over plain HTTP | HTTPS on a domain of your own |

## Project status

### Limited Support

These have been played on a phone, from the opening to the end of story chapter 2 (battle 2-12):

- the opening and the tutorials;
- the home screen;
- summons;
- parties;
- story scenes and story battles, with their results screens;
- treasure chests and battle items;
- equipment: pieces drop from quests, and players can wear, lock, upgrade and sell them;
- mana boards, unlocked with crystals;
- enemy drops, paid when the battle is won (tried in the *Item Dungeon* of the *Training* tab).

Items and lucre are kept, and items can be sold.

Little beyond that has been tested.

### Unsupported

- **Spending items and lucre on anything but equipment upgrades and mana boards.** The shops, character levels and
  weapons don't work. Trading in a shop shows an error, and nothing is spent. Resetting equipment isn't possible either,
  and gems can't be spent on a mana board.
- **Characters that enemies drop.** Gareth leaves out any drop that gives a character.
- **Quest missions.** Every mission shows as not achieved, and its reward is not paid.
- **Progress and gems.** Experience, rank and gems are not kept, and gems, tickets and stamina are not charged.
- **Security.** The server checks that each request comes from the phone its player signed up on, but it believes the
  quest results that phone reports, so players can cheat. Nothing is encrypted, and nobody has reviewed Gareth's security.
  Only let people you trust reach your server.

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
  reach the server: your computer's address on your own network, or a public address for the internet.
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
