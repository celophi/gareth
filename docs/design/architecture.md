# Architecture

Gareth pretends to be the game's old servers. The game on the phone is patched to point at Gareth instead, and from
then on it talks to Gareth exactly like it used to talk to the real thing. We can't change the game itself beyond that
patch, so the server has to speak the game's language as it is. That one fact explains a lot of the choices below.

## The big picture

```mermaid
flowchart LR
    phone["Phone<br/>patched game"]
    operator["Operator<br/>browser"]

    subgraph host["Your computer or server (Docker)"]
        proxy["proxy<br/>Caddy, HTTPS only"]
        server["server<br/>Gareth.Api"]
        dashboard["dashboard<br/>Gareth"]
        mongodb[("mongodb")]
        files[/"data/server<br/>game data, assets, keys"/]
    end

    phone -- "HTTPS 443" --> proxy
    proxy --> server
    phone -. "plain HTTP 8900, at home" .-> server
    operator -- "localhost 5107" --> dashboard
    dashboard -- "admin API, localhost 8901" --> server
    server --> mongodb
    server --> files
```

There are four containers, all in `compose.yaml`:

- **server** is the game server. It answers the game on port 8900, hands out the game's asset files, and has a
  separate admin API on port 8901 that only listens on localhost.
- **dashboard** is a small website for whoever runs the server. It shows what's going on and lets you change things
  like the game date. It only talks to the server through the admin API, with the admin key. It only opens on
  localhost, and if you set a dashboard password it asks for that too.
- **mongodb** holds the players and everything else that changes.
- **proxy** is Caddy, and it only runs when you host on a domain with HTTPS. It gets the certificate and passes
  requests on to the server. At home on your own network you can skip it and use plain HTTP.

The `data/server` folder is built by the tools from your own copy of the game. It has the game's data tables, the asset
files the phone downloads, and the server's keys. The server only reads it.

## The game's two halves

The phone actually talks to Gareth in two different ways, because the game is really two things glued together.

- **GGL** (the Gree Game Library) is the Java part of the app. It looks after the device's identity, name filtering and
  payments. It sends plain JSON to `/v1.0/...`.
- **The game itself** is the Unity part. It sends everything else to `/api/...` in its own format: JSON, gzipped, then
  scrambled with a simple cipher, and signed with the device's key.

Gareth answers both. [Signing in](sign-in.md) shows how they work together when a phone first starts the game.

## How the code is split up

```mermaid
flowchart TD
    api["Gareth.Api<br/>endpoints, the game's wire format, checks on every request"]
    app["Gareth.Application<br/>services: load what's needed, ask the domain, save"]
    domain["Gareth.Domain<br/>the game's rules"]
    infra["Gareth.Infrastructure<br/>MongoDB, game data files, clock, random"]
    dashboard["Gareth<br/>the dashboard"]
    shared["Gareth.Shared<br/>what the admin API and dashboard both use"]
    tools["Gareth.Tools<br/>start, patch, backup, dump, ..."]

    api --> app --> domain
    api --> infra
    infra --> domain
    infra --> shared
    dashboard --> shared
    api --> shared
    tools --> shared
```

The build checks these arrows ([BSP0025](../coding-rules.md#bsp0025)).

The idea is simple. The **domain** decides and everything else gathers.

- **Gareth.Domain** has the rules of the game and nothing else. It doesn't know about HTTP or MongoDB. If you want to
  know what happens when a quest finishes, or when a friend request is allowed, this is where to look.
- **Gareth.Application** has a service for each area (quests, friends, gifts and so on). A service loads what the rules
  need, asks the domain, and saves the result. It doesn't make game decisions itself.
- **Gareth.Api** is the edge. It reads the game's requests, turns them into calls to a service, and writes the answer
  back in the format the game expects. All the odd details of the game's protocol stay here.
- **Gareth.Infrastructure** is everything that touches the outside world: MongoDB, the game's data tables, the clock
  and random numbers. Tests replace these with fakes. It fills in the interfaces the domain declares, and the Api
  plugs it in when it starts, so the services never know it's there.
- **Gareth.Tools** is the command line tool (`./gareth`). It prepares the game data, patches the game, backs up a
  phone, and starts and stops the containers.

### The player

Most of what the game does changes one player, so the player is the center of the domain. A player is made of
**owned parts**, like the wallet, the armory or the quest log. Each part keeps its own rules, and the player
coordinates them. Every change to a player is loaded, changed and saved as one piece, with a version number so two
saves can't quietly overwrite each other.

The few things that involve more than one player, like a friendship or a co-op room, are stored on their own instead of inside both players.
[Data](data.md) has more on this.

[Where code goes](code.md) has the practical side: what goes in each project when you add something.

## Testing

Most tests call the real endpoints, with all of Gareth's own code running, and only fake the outside world. They're
written as given, when, then, so they read like a description of the game. [Testing](testing.md) has the details.
