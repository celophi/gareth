# Glossary: the ubiquitous language

These are the terms Gareth's code, tests and documents use.
They follow the game client's own names.

| Term | Context | Meaning |
| --- | --- | --- |
| **Account number** | Shared kernel | The server's own sequence number for a device, starting at 1. Every other id is derived from it, so they never change and never repeat |
| **Device account** | Identity | A device registered with the Gree Game Library (GGL). It is created by GGL `initialize` and identified by its GGL uuid |
| **GGL** | Identity | Gree Game Library: the Java platform layer of the client. It handles device identity, moderation (name filtering) and payment. It talks plain JSON on `/v1.0/*` |
| **GGL uuid** | Identity | The device account's GGL identity: 32 hex characters, issued by `initialize`. The client sends it as `xoauth_requestor_id` |
| **Device public key** | Identity | The RSA public key a device sends at `initialize`. The device signs its later GGL requests and all its game requests with the matching private key |
| **Request signature** | Identity | What a device signs a request with: `oauth_signature` on GGL requests, `x-signature` on game requests. The server checks it with the device public key, and accepts each game request once, within 5 minutes of when it was sent. `client/id` is the exception: the game sends it before its clock is set, so only its signature is checked |
| **x_uid** | Identity | The device account's GGL user id, a 16-digit decimal: 1000000000000000 + account number. The client caches it and refuses a different one later |
| **Player** | Players | A game account, which the client calls the *user*. It is enrolled by `client/id` the first time a device reaches the game |
| **User id** | Players | The player's id as the game client knows it: 1000000 + account number. The client sends it as `x-player-id` after `client/id` and shows it as "Player ID" |
| **Enroll** | Players | Create the player for a device account. It happens once: enrolling again returns the same player |
| **Player profile** | Players | A player's name, comment, gender and favourite master character |
| **User status** | Players | The client's summary of a player: profile, user rank, stamina, event stamina, selected party and registration time |
| **User rank** | Players | The player's level and experience |
| **Stamina** | Players | The resource that quests cost. A new player starts with full stamina (50) |
| **Tutorial** | Players | One tutorial step, by master tutorial id. A player's completed tutorials only grow: new ids are merged in, never replacing the list |
| **Master data** | Master data (planned) | The game's static tables (characters, quests, lotteries and so on), shipped with the client. The server must agree with them |
| **Party** | Roster (planned) | Up to three slots, each with a main and a sub character. A player has seven parties |
| **Lottery** | Gacha (planned) | A gacha banner. A draw picks rewards by the lottery's rate groups |
| **Request record** | Operations | One logged client request: time, method, path, status, duration and player id |
