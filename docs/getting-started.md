# Getting started

This guide takes you from your own copy of the game to a phone playing on your own server. You copy the game's files
off a phone, let the tools build the server's data and a changed client from them, start the server with Docker, and
install the client.

It takes an afternoon, most of it waiting for files to copy.

## 1. What you need

- **A phone that still has the game's last update, in English, with its assets downloaded.** Don't uninstall the game:
  that deletes the assets, and the game's own servers can't send them again. A backup you made of them earlier works
  too.
- **The game's APK**, version 1.13.1 (7542). Step 3 copies it off the phone.
- **A computer** with Windows, macOS or Linux, and about 20 GB of free space.
- **[Docker](https://docs.docker.com/get-started/get-docker/)**, with Docker Compose. Docker Desktop includes it.
- **[adb](https://developer.android.com/tools/releases/platform-tools)**, the Android tool that copies files from a
  phone and installs apps. It is in the Platform Tools download.

The phone you play on needs a 64-bit ARM processor, which nearly every Android phone has. It can be the same phone.

## 2. Get Gareth

Make a folder for your server, such as `gareth`. From the
[latest release](https://github.com/celophi/gareth/releases/latest), download these into it:

- `compose.yaml`
- the `gareth-tools` archive for your computer:

| Computer | Archive |
| --- | --- |
| Windows | `win-x64` |
| Mac with Apple silicon | `osx-arm64` |
| Mac with an Intel processor | `osx-x64` |
| Linux | `linux-x64`, or `linux-arm64` for an ARM computer |

Unpack the archive and move the `gareth-tools` program next to `compose.yaml`. Then open a terminal in that folder.
Every command in this guide runs there.

```bash
./gareth-tools --help
```

On Windows, type `.\gareth-tools.exe` in place of `./gareth-tools`. On a Mac, if it won't open because it comes from an
unidentified developer, run `xattr -d com.apple.quarantine gareth-tools` once.

## 3. Copy the game off the phone

Turn on [USB debugging](https://developer.android.com/studio/debug/dev-options) on the phone, plug it in and accept
the question it asks. `adb devices` should list it. The phone does not need to be rooted.

Make the folder the tools look in:

```bash
mkdir -p data/originals     # on Windows: mkdir data\originals
```

### The APK

Ask the phone where it is:

```bash
adb shell pm path com.square_enix.android_googleplay.EchoesofManaww
```

It answers `package:` and a path that ends in `base.apk`. Copy that file, with your own path in place of this one. If it lists several
files, the game was installed in parts, which Gareth doesn't support.

```bash
adb pull /data/app/.../base.apk data/originals/echoes-of-mana.apk
```

### The assets

```bash
adb pull /sdcard/Android/data/com.square_enix.android_googleplay.EchoesofManaww/files/UnityCache
```

This copies about 6 GB in 20,000 small files. **It shows nothing for the first 10 minutes or so**, while it lists them.
The whole copy took 20 minutes on the phone this guide was tried with. Keep yours plugged in.

Then pack the folder into a zip. It can have any name:

```bash
zip -r -0 data/originals/device-data.zip UnityCache             # Linux
tar -a -cf data/originals/device-data.zip UnityCache            # Windows and macOS
```

Keep this zip somewhere safe. It can't be downloaded again. You can delete the `UnityCache` folder after step 4.

## 4. Check what you have

```bash
./gareth-tools verify
```

```
Checking the files in /home/you/gareth/data/originals
  APK          echoes-of-mana.apk: 1.13.1 (7542), usually named com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542.apk
  device data  device-data.zip: 1.13.1 (7542), all 9985 files
Found the APK and a complete device data backup for 1.13.1 (7542).
```

If it finds missing or damaged files, copy the assets again.

**If `verify` warns that these are not the files Gareth is built for**, you can still go on. The next steps warn you too,
and then try. But Gareth is made for version 1.13.1 with its English data, and nothing else is tested or supported: a
step may fail, or the game may not work properly. [Tools](tools.md#the-originals) says what to expect.

## 5. Build the server's data

```bash
./gareth-tools keygen       # the key your server signs its answers with
./gareth-tools prepare      # the game's tables and assets, about 7 GB
```

Both write to `data/server`. Back up `data/server/keys`: every client you patch trusts only this key.

## 6. Start the server

Make a file named `.env` in the same folder, with a long random value of your own:

```
GARETH_ADMIN_KEY=replace-this-with-something-long-and-random
```

Then start everything:

```bash
docker compose up -d
```

The first time, this downloads the server's images. Open the dashboard at <http://localhost:5107> to see the server's
status, the accounts and the requests phones make. If it can't reach the server, `docker compose logs server` says why.

## 7. Patch the client

The client has to know your server's address before you install it, so decide how phones will reach the server.

**Over Wi-Fi**, use your computer's address on your network, such as `192.168.1.20`. Give the computer a fixed address
in your router's settings, because the address is built into the client. Allow port 8900 through the computer's
firewall.

```bash
./gareth-tools patch --server http://192.168.1.20:8900
```

**Over USB**, use the phone's own address, and let adb pass it on to the computer:

```bash
./gareth-tools patch --server http://127.0.0.1:8900
adb reverse tcp:8900 tcp:8900
```

Run the `adb reverse` line again each time you plug the phone in.

Either way, the patched client is in `data/client`, with a name that ends in `_gareth.apk`.

Back up `data/client/apk-signing.pem`. Android accepts an update only when it is signed with the same key, so without it
players have to uninstall the game before they can install your next build.

## 8. Install and play

Android won't install your client over the original game, so the original has to go first. **Uninstalling it deletes
its assets. Do it only after `verify` found your backup complete.**

```bash
adb uninstall com.square_enix.android_googleplay.EchoesofManaww
adb install data/client/com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542_gareth.apk
```

Start the game. It downloads its assets from your server, several GB, and starts a new player. Progress from the
original game is not carried over.

To install it on a phone without a computer, copy the APK to the phone and open it there. Android asks you to allow
installing apps from that source.

## Later

| To | Do this |
| --- | --- |
| Stop the server | `docker compose down`. Players are kept |
| Back up the players | `docker compose exec -T mongodb mongodump --quiet --db gareth --archive=/tmp/players`, then `docker compose cp mongodb:/tmp/players players.archive` |
| Update Gareth | Download the new `compose.yaml` and `gareth-tools`, then `docker compose up -d`. The release notes say if you need to run `prepare` or `patch` again |
| Change the server's address | Run `patch` again and install the new APK over the old one. Players keep their data |

## When something goes wrong

| What you see | What to do |
| --- | --- |
| `docker compose up` says that `data/server` does not exist | Run `keygen` and `prepare` first, in the folder that has `compose.yaml` |
| The server keeps restarting, and its log says there is no response signing key | Run `keygen`. If the key is a link to another folder, replace it with the file itself |
| The dashboard says it can't reach the server | Check that `GARETH_ADMIN_KEY` is set in `.env`, then run `docker compose up -d` again |
| The game says it can't connect | Open `http://<your server>:8900/maintenance` in the phone's browser. If that fails too, the address, the firewall or `adb reverse` is the problem. If it downloads a small file, the server is reachable: check that you patched the client for this address |
| `adb install` says `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | The installed game is signed with another key. Uninstall it first |
| The game stops at a black screen after a quest | A [known limit](../README.md#unsupported) for some chapters |

Still stuck? [Open an issue](https://github.com/celophi/gareth/issues) with what you did and what you saw. Don't attach
the game's files, your keys or your backup.
