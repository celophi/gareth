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
| `GARETH_DATA` | `./data/server` | The server's data folder, which also holds its key |
| `GARETH_VERSION` | the release the file came with | The release to run |
| `GARETH_DASHBOARD_PORT` | `5107` | The dashboard's port. Only this computer can reach it |
| `GARETH_DATABASE_PORT` | `27017` | MongoDB's port. Only this computer can reach it |
| `GARETH_CHARGE_STAMINA` | `true` | Whether quests cost stamina. Set it to `false` to let players play without waiting for stamina |
| `GARETH_CALENDAR_SHIFT_WEEKS` * | `0` | How many weeks back the game's date is, to play old events again. `start --game-date` sets it (see [old events](tools.md#old-events)) |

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
| `Ggl:PlaceholderKeyword` | Api | The one word in the name filter list the game downloads, chosen so it never matches a real name. With an empty list the game refuses every name |
| `Gameplay:ChargeStamina` | Api | Whether quests cost stamina (default `true`). With `false` the bar still shows, but nothing is taken from it |
| `Calendar:ShiftWeeks` | Api | How many weeks back the game's date is (default `0`, at most 5200). The game's clock, the times it is sent, and the event and campaign dates all move by it; stored times do not |
| `Admin:ApiKey` | Api | Key the admin endpoints require in `X-Admin-Key`. Empty refuses every admin call |
| `Api:BaseUrl`, `Api:AdminKey` | Dashboard | Where the API is, and the admin key to send |

If a setting is missing or can't be used, such as an empty `Signing:PrivateKeyPath` or a `Game:CatalogHash` that isn't
32 hexadecimal characters, the server or dashboard stops as it starts and its log says which setting to fix.

A relative folder is resolved from the app's own folder. The Docker image sets the folders and the key's path to
places under `/data`, where the compose file mounts `GARETH_DATA`.

The defaults are in each project's `appsettings.json`. When you run from source, the development values in its
`appsettings.Development.json` apply on top.

## Before you let others in

- **The admin API** (`/admin`) is on the same port as the game. Use a long random key.
- **The dashboard has no sign-in.** The compose file lets only the computer it runs on reach it. Keep it that way, or
  put a proxy that asks for a password in front of it.
- **MongoDB has no password** in the compose file, and only that computer can reach it.
- **HTTPS:** put a reverse proxy with a certificate from a public authority in front of port 8900, and
  run `start --address https://<host>`, then `patch` and `deploy`. The whole address can be at most 34 characters.
  The proxy has to pass the `Host` header and the path on exactly as the phone sent them, including the repeated slashes
  in the path. Phones sign both when they sign in, so the server refuses them if the proxy changes either. Nobody has
  tried this yet.
