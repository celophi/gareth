# Tools

`gareth-tools` builds everything a server needs from your own copy of the game. It never connects to the internet, and
it doesn't change your originals. [Getting started](getting-started.md) shows the commands in the order you need
them. Run from source, each one is `dotnet run --project src/Gareth.Tools -- <command>`.

Every path is relative to the folder you run it in. From source, that is the repository's folder, and git ignores `data/`:

| Folder | What goes there |
| --- | --- |
| `data/originals/` | Your APK and device data backup. Copies or symbolic links both work |
| `data/server/keys/` | The private key the server signs its responses with |
| `data/server/master/` | The game's master data tables, as JSON |
| `data/server/cdn/` | The asset bundles the server hosts in place of the game's CDN |
| `data/server/assetpacks/` | The asset packs inside the APK, which the CDN also serves |
| `data/client/` | The key you sign the client with, and the patched APK |

## The originals

The tools recognise both files by what is in them, so they can have any name.

**Gareth is built for, and only tested with, version 1.13.1 and its own data.** You can try other files: the tools warn
you and carry on. They may stop with an error, or finish and make a server or a game that doesn't work, and that is not
something Gareth supports.

**The APK** is the Google Play release for arm64-v8a, unchanged. Another one must have a name that ends in `.apk`:

| Version | SHA-256 |
| --- | --- |
| 1.13.1 (7542) | `30be8f83251c99dd7ec6aded634ae1f30c2a2dc2faae6b9ec2f33b7ee627f108` |

**The device data backup** is a zip with the game's `UnityCache/Shared` folder, from a device that has the game's last
update in English. The folder can be at any depth, and other files are ignored, so a zip of the whole
`Android/data/com.square_enix.android_googleplay.EchoesofManaww` folder works too. A backup
from another version or in another language can be tried as well, and so can one with files missing or damaged, which
are left out. If yours also has the game's private
storage (`data/data/...`), it holds that device's original account and key, so don't share it.

## `verify`

Checks that your APK is the one Gareth is built for and that the backup has every asset the game needs. An asset is
damaged when its length is not the length its own header gives. It exits with code 1 when anything differs, even if you
can still try `prepare` and `patch`.

| Option | Default | |
| --- | --- | --- |
| `--originals` | `data/originals` | The folder with your APK and device data backup |

## `keygen`

Makes the key the server signs its responses with. It keeps an existing key unless you pass `--force`. Every client you patch carries the public half of
this key, so a new key means patching every client again.

| Option | Default | |
| --- | --- | --- |
| `--output` | `data/server/keys/response-signing.pem` | Where to write the key |
| `--force` | | Replace an existing key |

## `prepare`

Builds the server's data from your originals. It needs about 7 GB:

- `data/server/assetpacks/`: the APK's 408 asset packs.
- `data/server/master/`: the master data tables Gareth reads, decrypted with the password in your APK, as JSON.
- `data/server/cdn/`: the 9,984 asset bundles in the device data backup, under the names the client downloads
  them by, and the last asset catalog the game's own CDN served, which lists them. English is
  the only language it has text and images for.

Run it again to repair the folder: it writes the asset packs and tables again, and copies only the CDN files
that are missing or have the wrong size. At the end it prints the value `Game:CatalogHash` must have. With Docker that
is already set, unless your backup is from another version or language: then put it in `.env` as `GARETH_CATALOG_HASH`.

| Option | Default | |
| --- | --- | --- |
| `--originals` | `data/originals` | Where to find the APK and the device data backup. Use `--apk` and `--device-data` to name the files instead |
| `--output` | `data/server` | The server's data folder |

## `patch`

Builds the client for your server from the original APK. It points the game's server, CDN,
maintenance and GGL addresses at `--server`, swaps in the public half of your response key, turns off the
end-of-service checks and the GGL library's response signature check, and allows plain HTTP. It also
changes Unity's `buildDate`: Unity keeps an extracted copy of the addresses and only extracts it again when
that date changes, so without it a phone that updates from an earlier build would keep the old address.
It then signs the APK, checks that it differs from the original only where a patch says it should, and writes
`data/client/com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542_gareth.apk`. It needs no Java or
Android SDK.

It stops if the code or an address it should change is not where it expects, because a client changed in the wrong
place would only crash. That is what usually happens with another version of the game.

| Option | Default | |
| --- | --- | --- |
| `--server` | | The address players reach your server at: `http://` or `https://`, a host and an optional port, no path. At most 34 characters, the length of the shortest address it replaces |
| `--originals` | `data/originals` | Where to find the APK. Use `--apk` to name the file instead |
| `--response-key` | `data/server/keys/response-signing.pem` | The key from `keygen`. It must be RSA-1024 |
| `--signing-key` | `data/client/apk-signing.pem` | The key the APK is signed with. Made the first time if it is missing |
| `--output` | `data/client/<original name>_gareth.apk` | Where to write the patched APK |

Keep `data/client/apk-signing.pem` safe. Android only installs an update signed with the same key, so if you
lose it or change it, every player has to uninstall the game, losing its local data, before they can install
your next build. For the same reason players must uninstall the Google Play release before installing yours
the first time. Getting the APK to your players is up to you.
