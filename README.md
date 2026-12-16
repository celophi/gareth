# Gareth

[![Tests and coverage](https://github.com/celophi/gareth/actions/workflows/coverage.yml/badge.svg?branch=master)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Line coverage](https://github.com/celophi/gareth/raw/badges/line-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Branch coverage](https://github.com/celophi/gareth/raw/badges/branch-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)

Echoes of Mana shut down, and its Android client stopped working with it. Gareth is a game server that client can
play on again. It comes with a dashboard for whoever runs the server, and tools that build everything the server
and the client need from your own copy of the game.

Gareth works with version 1.13.1 (7542), the game's last, in English.

> Gareth is a fan project. It is not affiliated with or endorsed by Square Enix or WFS, and it includes none of the
> game's files. *Echoes of Mana* belongs to its owners.

## Run a server

You need:

- your own copy of the game: the APK, and the asset files from a phone that still has the game's last update;
- a computer with Docker and about 20 GB of free space.

**[Getting started](docs/getting-started.md)** takes you from there to a phone playing on your server. You don't need
to build anything: each [release](https://github.com/celophi/gareth/releases) has the tools for Windows, macOS and
Linux, and the server runs from Docker images.

**If the game is still installed on a phone, don't uninstall it.** Its asset files are deleted with it, and the
game's own servers can't send them again.

## What works

A fresh install plays through the opening, the tutorial and the summon, and on into the story quests. It has been
played on a phone as far as story battle 1-5. Parties, the summons and the home screen work too.

What doesn't work yet:

- **Equipment drops.** Equipment a quest should drop is not kept, and chapters whose drops are only equipment stop at
  a black screen after the results.
- **Quest missions.** Every mission shows as not achieved, and its reward is not paid.
- **The economy.** Experience, gold and rank are not kept, and gems, tickets and stamina are not charged.
- **Cheating.** The server believes the quest results the client reports.
- **Player security.** The server does not check the client's signatures, so someone who can reach it could pose as
  another player. Run it for yourself and people you trust, not for the public.
- **Languages.** Only English.

## Documents

- [Getting started](docs/getting-started.md): from your own copy of the game to a phone playing on your server.
- [Tools](docs/tools.md): what `verify`, `keygen`, `prepare` and `patch` do, and their options.
- [Configuration](docs/configuration.md): the server's and the dashboard's settings.
- [Contributing](CONTRIBUTING.md): running from source, how the code is organised, the tests and the coding rules.
- [Glossary](docs/glossary.md): the terms the code uses.

## License

Copyright (C) 2026 Christopher Harris (celophi).

Gareth is free software under the [GNU Affero General Public License, version 3](LICENSE). You can use, change and
share it under that license. If you run a changed version for other people, you must offer them its source code. It
comes with no warranty.

Some parts come from other projects: see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
