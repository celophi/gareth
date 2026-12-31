# Signing in

There are no usernames or passwords in this game. A phone *is* the account. When the game is first opened it makes a
key pair, sends the public half to the server, and from then on signs every request with the private half. Gareth
keeps the public key and checks each request against it.

This page walks through the four times that matters: a fresh install, every request after that, moving to another
phone, and deleting your data.

## A few ids first

One phone ends up with a handful of ids, and they're all worked out from one number, so they never change.

| Id | Looks like | What it is |
| --- | --- | --- |
| Account number | `5` | Gareth's own number for the device, counting up from 1 |
| GGL uuid | 32 hex characters | The device's identity in GGL, the Java half of the app |
| x_uid | `1000000000000005` | The device's user id in GGL: 1000000000000000 + account number |
| User id | `1000005` | The player id the game shows as "Player ID": 1000000 + account number |

## A fresh install

```mermaid
sequenceDiagram
    autonumber
    participant Phone
    participant GGL as Gareth, GGL routes (/v1.0)
    participant Game as Gareth, game routes (/api)
    participant DB as MongoDB

    Note over Phone: makes a new RSA key pair
    Phone->>GGL: auth/initialize (device id, public key)
    GGL->>DB: next account number, save the device account
    GGL-->>Phone: GGL uuid
    Phone->>GGL: auth/authorize (signed with the new key)
    GGL-->>Phone: GGL uuid
    Phone->>GGL: auth/x_uid (signed)
    GGL-->>Phone: x_uid
    Phone->>Game: user/client/id (x-player-id = x_uid, signed)
    Note over Game: the game hasn't set its clock yet,<br/>so only the signature is checked
    Game->>DB: enroll the player, once
    Game-->>Phone: user id
    Phone->>Game: title/start (x-player-id = user id, signed)
    Phone->>Game: user/gets
    Game-->>Phone: everything about the player
```

A few things worth knowing:

- `initialize` is the only request that isn't signed with the device key, because the server doesn't have the key yet.
  That's why it has its own rate limit: 10 new accounts an hour per address.
- `client/id` happens on every launch, not just the first. Enrolling is safe to repeat: the second time it just returns
  the same player.
- After `client/id` the game switches from sending the x_uid to sending the user id. Both point at the same account
  number, so Gareth accepts either.
- `user/gets` also carries any battle the player was in when the game closed. That's how the game knows to ask
  "Resume quest?". Saying yes sends nothing, the game rebuilds the fight from what `user/gets` gave it. Saying no sends
  `quest/cancel`.

On a normal launch the phone already has its key and uuid, so it skips `initialize` and starts at `authorize`.

## Every request after that

Every game request carries a signature in the `x-signature` header. The phone builds it like this:

1. Join the player id, a shared key from the game, the client and asset versions, the time it was sent
   (`x-client-timestamp`) and a message id, then add the body.
2. Base64 that, and sign it with the device's private key (RSA with SHA-1).

Gareth does the same steps and checks the result.

```mermaid
sequenceDiagram
    participant Phone
    participant Check as GameSignatureMiddleware
    participant DB as MongoDB

    Phone->>Check: POST /api/... with x-signature
    Check->>DB: device account for x-player-id
    Note over Check: 1. signature matches the device's public key?
    Note over Check: 2. sent within 5 minutes of now?
    Check->>DB: remember this request (forgotten after 5 minutes)
    Note over Check: 3. seen it before? then refuse
    Check-->>Phone: on to the endpoint, or refused
```

The three checks each stop something different:

1. **The signature** means only the phone that signed up can act as that player.
2. **The time** means an old request can't be sent again tomorrow.
3. **Remembering requests** means a request can't be sent twice within those 5 minutes either. Gareth keeps a hash of
   each request in MongoDB and lets MongoDB delete it once it's too old to matter.

GGL requests are checked the same way in spirit, but use the OAuth 1.0 header the GGL library sends.

The time check is also where the game date comes in. If you've set the game's date back from the dashboard, the phone
thinks it's a different day, so Gareth has to work out which date the phone is on before it can compare the times.
[Time](time.md) explains how.

## Moving to another phone

This is the game's *Data Transfer*. The old phone gets a code and sets a password. The new phone types both in and
becomes that player.

```mermaid
sequenceDiagram
    autonumber
    participant Old as Old phone
    participant New as New phone
    participant Gareth
    participant DB as MongoDB

    Old->>Gareth: GET /v1.0/migration/code (signed)
    Gareth->>DB: save a 12 character code
    Gareth-->>Old: code
    Old->>Gareth: migration/password/register (signed)
    Gareth->>DB: save a salted hash of the password

    New->>Gareth: migration/code/verify (code, password)
    Note over Gareth: 5 wrong passwords locks the code
    Gareth-->>New: token, a new uuid, the old player's x_uid
    New->>Gareth: /api/migration/name/gets (not signed by the old key)
    Note over Gareth: allowed for 30 minutes after a verify
    Gareth-->>New: the player's name, to confirm
    New->>Gareth: /v1.0/migration (token, the new phone's public key)
    Gareth->>DB: point the device account at the new uuid and key, use up the code
    Note over New: restarts and signs in normally
```

The awkward bit is `name/gets`. The new phone asks for the old player's name but signs with its own key, or doesn't
sign at all on a fresh install. So for 30 minutes after a successful verify, that one route answers without the usual
check. Nothing else does.

Once the transfer is done the old phone's signatures stop working straight away, because its uuid doesn't point at an
account anymore.

## Deleting your data

*Delete User Data* on the title screen starts a new game on the phone. Gareth doesn't actually delete the old player.
It moves the device to a fresh account number, so the next sign-in makes a new player.

```mermaid
sequenceDiagram
    participant Phone
    participant Gareth
    participant DB as MongoDB

    Phone->>Gareth: /api/user/delete
    Gareth->>DB: cancel the player's transfer code
    Gareth->>DB: delete the player's friendships and friend requests
    Gareth->>DB: move the device account to a new account number
    Gareth-->>Phone: done
    Note over Phone: back to the title, starts a new game
```

The device moves last. If something goes wrong before that, the player still has their account and can delete again, so no
transfer code or friendship is left behind.

The old player is still in the database, so an operator can bring it back with an import. Without a device account
though, it's left out of friend lists, search and suggestions, and nobody can sign in as it.

## What this does and doesn't protect

It stops one player from acting as another, and it stops requests being replayed. It doesn't stop a player from
cheating with their own account. The game reports its own battle results, and Gareth can only check those against the
game's data, not prove them. Use HTTPS when you play over the internet, so nobody in between can watch the traffic.
