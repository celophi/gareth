# Configuration

With Docker, the settings are in a file named `.env` next to `compose.yaml`. The [`start`](tools.md#start) command writes
the ones marked with a star. After you change one yourself, run `start` again.

| Variable | Default | Meaning |
| --- | --- | --- |
| `GARETH_ADDRESS` * | none | The address phones reach the server at. `patch` and `deploy` use it too |
| `GARETH_PORT` * | `8900` | The port the server uses on this computer |
| `GARETH_ADMIN_KEY` * | a random key | The key the dashboard reads the server with. Without it the server refuses the dashboard |
| `GARETH_CATALOG_HASH` * | the hash `prepare` prints for 1.13.1 | The asset catalog clients load |
| `GARETH_APK` * | none | The original APK, if you named one |
| `GARETH_DATABASE_PASSWORD` * | a random password | The password the server signs in to MongoDB with. Without it, MongoDB has no password. Once the database has one, keep this line: it can't be read back |
| `GARETH_DOMAIN` * | none | With an `https://` address, the domain Gareth's own proxy gets a certificate for |
| `COMPOSE_PROFILES` * | none | `https` runs Gareth's own proxy |
| `GARETH_PROXY` * | none | `own` when your own proxy or tunnel answers the address. `start --own-proxy` sets it |
| `GARETH_BIND_ADDRESS` * | every address | Where the server's port listens. Behind a proxy, `start` sets `127.0.0.1`, so only a proxy on this computer reaches it. For your own proxy on another machine, set this computer's network address instead: `start` keeps a value you set |
| `GARETH_TRUSTED_PROXIES` * | none | The networks whose `X-Forwarded-For` and `X-Forwarded-Proto` headers the server believes. Behind a proxy, `start` sets the private networks, and keeps a value you set, such as your proxy's own address |
| `GARETH_DATA` | `./data/server` | The server's data folder, which also holds its key |
| `GARETH_VERSION` | the release the file came with | The release to run |
| `GARETH_DASHBOARD_PORT` | `5107` | The dashboard's port. Only this computer can reach it |
| `GARETH_DASHBOARD_PASSWORD` | none | A password the dashboard asks for before it opens. Empty opens it without one |
| `GARETH_DATABASE_PORT` | `27017` | MongoDB's port. Only this computer can reach it |
| `GARETH_ADMIN_PORT` | `8901` | The admin API's port, for `start` and the dashboard. Only this computer can reach it |
| `GARETH_REQUESTS_PER_MINUTE` | `600` | How many game requests one address can make a minute, counting the notice pages and their images. `0` turns the limit off |
| `GARETH_NEW_ACCOUNTS_PER_HOUR` | `10` | How many accounts one address can make an hour. `0` turns the limit off |
| `GARETH_ASSET_MB_PER_DAY` | `20000` | How many megabytes of the game's assets one address can download a day (UTC). A new phone downloads about 7,000. `0` turns the limit off |
| `GARETH_CHARGE_STAMINA` | `true` | Whether quests cost stamina. Set it to `false` to let players play without waiting for stamina |
| `GARETH_PHOTON_APP_ID` | none | The App ID of your Photon app, which co-op battles go through. Empty turns co-op off. [Setting up co-op](coop.md) has the steps |
| `GARETH_BLOCKED_WORDS` | none | Words players can't use in their names, separated by commas, such as `rabite,darklord`. The game checks names on the phone, so a change reaches a phone the next time the game starts. A name that contains one of them, in any case, is refused |

The compose file passes them on as the settings below. To change another setting, add it to the service's
`environment`, with `__` in place of `:`. For example, `Maintenance__Enabled: 1`.

| Setting | Project | Meaning |
| --- | --- | --- |
| `ConnectionStrings:Gareth` | Api | MongoDB URL; its path names the database (default `mongodb://localhost:27017/gareth`) |
| `Signing:PrivateKeyPath` | Api | PEM private key that signs game responses, made by `keygen`. A relative path is resolved from the project folder |
| `Game:ServerHash` | Api | Value of `x-server-hash` (default `gareth`) |
| `Game:CatalogHash` | Api | Sent as `x-asset-hash` when set: the asset catalog clients should load. `prepare` prints it. Leave empty if the server does not host assets |
| `MasterData:Directory` | Api | The master data tables (default `data/server/master`). The server reads them all as it starts, and stops if the folder is missing, lacks a table, or was built for another version of Gareth |
| `Cdn:Directory`, `Cdn:ApkPackDirectory` | Api | The hosted asset bundles and the APK's asset packs (defaults `data/server/cdn` and `data/server/assetpacks`) |
| `Maintenance:Enabled`, `:Start`, `:End`, `:Region` | Api | The maintenance notice |
| `Ggl:AppId` | Api | `x_app_id` returned with the x_uid |
| `Ggl:PlaceholderKeyword` | Api | The first word in the name filter list the game downloads, chosen so it never matches a real name. With an empty list the game refuses every name |
| `Ggl:BlockedWords` | Api | The blocked words above. Each goes into the name filter list as a word the game refuses |
| `Gameplay:ChargeStamina` | Api | Whether quests cost stamina (default `true`). With `false` the bar still shows, but nothing is taken from it |
| `Coop:PhotonAppId` | Api | The Photon App ID above, sent to phones with each co-op room. Empty turns co-op off. Anything else must be an App ID |
| `Admin:ApiKey` | Api | Key the admin endpoints require in `X-Admin-Key`. Empty refuses every admin call |
| `Admin:Port` | Api | When set, the admin endpoints answer only on this port, and every other port says they don't exist. The Docker image sets `8901` and listens on both ports |
| `Proxy:TrustedNetworks` | Api | Networks such as `172.16.0.0/12,10.0.0.0/8`, separated by commas or spaces, whose forwarded headers the server believes. Empty believes none, and the server sees the proxy's address as the client's |
| `Limits:RequestsPerMinute`, `Limits:NewAccountsPerHour` | Api | The two limits above, counted for each client address (defaults `600` and `10`; `0` turns one off). A request over a limit gets `503` with a `Retry-After` header, which the game shows as "[S2-599]" before going back to the title screen, and the server's log says which address it was |
| `Limits:AssetMegabytesPerDay` | Api | The asset limit above (default `20000`, a megabyte being 1,000,000 bytes; `0` turns it off), counted for each client address over the UTC day. A file that starts within the limit is sent whole. Once an address is over, each asset gets `503` with a `Retry-After` header that says when the day ends, and the server's log says which address it was |
| `Api:BaseUrl`, `Api:AdminKey` | Dashboard | Where the API is, and the admin key to send |
| `Dashboard:Password` | Dashboard | The password above. With one, every page asks you to sign in first, a sign-in lasts 12 hours while you use it, and an address gets 10 tries every 15 minutes |

If a setting is missing or can't be used, such as an empty `Signing:PrivateKeyPath` or a `Game:CatalogHash` that isn't
32 hexadecimal characters, the server or dashboard stops as it starts and its log says which setting to fix.

A relative folder is resolved from the app's own folder. The Docker image sets the folders and the key's path to
places under `/data`, where the compose file mounts `GARETH_DATA`.

The defaults are in each project's `appsettings.json`. When you run from source, the development values in its
`appsettings.Development.json` apply on top.

## Before you let others in

[Hosting on a domain](getting-started.md#hosting-on-a-domain) sets most of this up for you. What each part does:

- **HTTPS.** With an `https://` address, `start` runs a proxy, [Caddy](https://caddyserver.com), that gets a
  certificate from Let's Encrypt and renews it. The proxy passes the path and the `Host` header on exactly as the phone
  sent them, including the repeated slashes in the path: phones sign both when they sign in, so the server refuses them
  if a proxy changes either. If you use your own proxy or tunnel, it has to do the same.
- **The admin API** is on its own port, which only this computer can reach, and needs the key in `.env`. The proxy
  also refuses `/admin` and `/openapi`, so neither can be reached from outside even if a port is forwarded by mistake.
- **The dashboard only opens on this computer.** The compose file lets only the computer it runs on reach it, and the
  proxy never passes it on. Keep it that way. To make it ask for a password too, set `GARETH_DASHBOARD_PASSWORD`. To look at it from another computer, use an SSH tunnel, such as
  `ssh -L 5107:localhost:5107 you@your-server`, and open `http://localhost:5107`.
- **MongoDB has a password**, which `start` makes, and only this computer can reach it. A database from before v0.10.0
  gets the password the first time `start` runs, and keeps its players. If MongoDB runs on another computer, put
  `tls=true` and the password in `ConnectionStrings__Gareth`, and let only the server's address reach it.
- **Backups.** [`dump`](tools.md#dump) copies the database to a file while the server runs, and
  [`restore`](tools.md#restore) puts one back.
- **Replays.** The server remembers every signed request it accepts, in MongoDB, until it would be too old to accept
  anyway, and refuses the same request sent again, even after a restart.
- **Limits.** Each address can make 600 game requests a minute and 10 accounts an hour, and download 20 GB of assets a
  day. A phone that plays normally stays well under all three, and a new phone downloads about 7 GB. Players on one home network share an address, so raise them for a group that plays together.
- **Cheating.** The phone works out quest results itself, and the server can only check them against the game's own
  data. It keeps a ranked event score within what the quest's rules allow, and logs a warning when it lowers one, but
  it can't tell a lucky player from one who changed the damage they report. Only let in people you trust.
- **Nobody has reviewed Gareth's security.**
