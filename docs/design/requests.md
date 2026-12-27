# Requests

Every request from the game goes through the same steps in `Gareth.Api` before it reaches the code for its screen. The
order matters, and a few bugs have come from getting it wrong, so it's worth knowing.

## The steps

```mermaid
flowchart TD
    start(["Request from the phone"]) --> forwarded
    forwarded["Forwarded headers<br/>the real client address, if a trusted proxy sent it"] --> path
    path["Path normalization<br/>take off the region, tidy up the path"] --> log
    log["Request logging<br/>what the dashboard shows under recent requests"] --> errors
    errors["Exception handler<br/>turns refusals into an answer the game understands"] --> limits
    limits{"Rate limit<br/>too many from this address?"}
    limits -- "yes" --> refused(["503, try later"])
    limits -- "no" --> signature
    signature{"Signature check<br/>only on /api"}
    signature -- "bad" --> refusal(["refusal"])
    signature -- "good" --> turn
    turn["Player turn<br/>wait until this player's last request is done"] --> endpoint
    endpoint["Endpoint<br/>read the body, call a service"] --> service
    service["Service<br/>load, ask the domain, save"] --> answer
    answer(["Answer, in the game's format"])
```

Here's what each one is for.

- **Forwarded headers.** Behind Caddy every request looks like it comes from Caddy. If the proxy is trusted, Gareth
  reads the real address from the headers Caddy adds. The rate limit needs this, otherwise everyone would share one
  limit.
- **Path normalization.** Some requests start with the player's region, like `/us/api/...`. This takes it off the path
  and remembers it, and also cleans up double slashes, so routing works.
- **Request logging.** Every request is written to the log with its result and player, which is what the dashboard
  shows.
- **Exception handler.** When the code refuses something it throws a `GameException`. This step catches it and writes
  the answer. More on that below.
- **Rate limit.** Each address gets 600 requests a minute to `/api`, `/v1.0` and `/web` by default, and gets a 503
  with a `Retry-After` when it goes over. A new public route has to be covered too, or added to a short list in
  `GameRoutesSpecification` of routes that don't need it. Making new accounts has its own, much smaller limit: 10 an hour per address.
- **Signature check.** Every request to `/api` must be signed by the phone the player signed up on, and each one is only
  accepted once. This is also where Gareth works out which game date the phone is on. [Signing in](sign-in.md) and
  [time](time.md) go into the details.
- **Player turn.** Only one request per player runs at a time. If the game sends two at once, the second waits. This
  keeps two requests from loading the same player, both changing it and the last save winning.

After that the endpoint takes over. It decodes the body, calls a service, and the service does the real work.

## Inside one request

Here's a quest starting, which is a good example of the usual shape.

```mermaid
sequenceDiagram
    participant Phone
    participant Endpoint as QuestEndpoints
    participant Quests as QuestService
    participant Friends as FriendService
    participant Player as Player (domain)
    participant DB as MongoDB

    Phone->>Endpoint: POST /api/quest/start
    Note over Endpoint: decode the body<br/>(unscramble, gunzip, JSON)
    Endpoint->>Quests: start the quest
    Quests->>Friends: which helpers are really friends?
    Friends->>DB: read friendships (only if a helper came)
    Quests->>DB: load the player
    Quests->>Player: StartQuest(...)
    Note over Player: check stamina and tries,<br/>roll drops, record the helper,<br/>keep the battle so it can be resumed
    Quests->>Player: settle missions
    Quests->>DB: save, if the version still matches
    Quests-->>Endpoint: chapter, tickets, battle
    Endpoint-->>Phone: 200, encoded answer
```

The save only works if nobody else saved the player since it was loaded. If someone did, the service loads the player
again and has another go, up to three times. With the player turn step this almost never happens, but it's there in
case.

## The game's format

Game requests and answers aren't plain JSON. The body is JSON, then gzipped, then run through a small cipher, and the
content type is `application/game-body`. `GameBodyCodec` does both directions. The answer also carries a few headers
the game wants, like the server time (`x-server-timestamp`) and the hash of the asset catalog (`x-asset-hash`).

GGL requests (`/v1.0/...`) are just JSON, and they sign with OAuth 1.0 headers instead.

## When something is refused

This is the bit that surprises people. The game only has a short list of errors where it shows a message and lets the
player carry on. For anything else it shows a code like `[S1-1000001]` and sends the player back to the title screen.

So when Gareth refuses a game request, it still answers with a 200, and puts the game's own error code in the body,
the closest one it can find. If the game has no code that fits, the generic one is used. That's also why some rules
are better checked before the request is ever sent, which the game does itself for things like the number of tries
left.

Requests that aren't from the game, like the admin API, get a normal 400 with a problem description instead.
