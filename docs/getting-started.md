# Getting started

This guide takes you from your own copy of the game to a phone playing on your own server, at home or over the
internet. Read the warning below before anything else.

> [!CAUTION]
> ## Create a Backup of the Game
>
> If you still have the game installed on a device, you need to back it up first.
> **The game can no longer be downloaded. If you delete it, it is gone for good.** Reinstalling won't bring it back, and
> neither will this project because it does not include the game.
>
> **Until you have a backup, do not:**
>
> - uninstall or archive the game;
> - use "Clear storage" or "Clear data" on it in Android's settings;
> - reset, sell, trade in or recycle the phone.
>
> **Do this before anything else, even if you never run a server:**
>
> 1. **Run `./gareth backup`**, as [step 3](#3-back-up-the-game) shows. It only reads from the phone, and needs no root and
>    no server. Of the requirements below, you can skip Docker.
> 2. **Wait for it to say "The game is backed up."** If it says anything else, don't rely on the copy yet.
> 3. **Copy both files to at least two safe places**, such as an external drive and your own private cloud storage. One
>    copy on one computer is not enough.
>
> **The game's private data is not in the backup.** That is the original account's identity and the game's settings.
> Android only lets a rooted phone copy it, and Gareth doesn't need it. **Don't root the phone to get it before you have
> a backup: rooting usually erases the phone, and the game with it.** [More about private data](#what-cant-be-backed-up).

## 1. Requirements

- **A phone that still has the game's last update, in English, with its assets downloaded**, or a backup you made of
  them earlier.
- **The game's APK**, version 1.13.1 (7542). Step 3 copies it off the phone too.
- **A computer** with Windows, macOS or Linux, and about 20 GB of free space.
- **[Docker](https://docs.docker.com/get-started/get-docker/)**, with Docker Compose. Docker Desktop includes it. A backup
  doesn't need it.
- **[adb](https://developer.android.com/tools/releases/platform-tools)**, the Android tool that copies files from a
  phone and installs apps. It is in the Platform Tools download.
- **Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download)**, unless you use a release.

The phone you play on needs a 64-bit ARM processor, which nearly every Android phone has. It can be the same phone.

## 2. Get Gareth

```bash
git clone https://github.com/celophi/gareth.git
cd gareth
./gareth --help
```

On Windows, type `.\gareth` in place of `./gareth`. Every command in this guide runs in this folder.

### Or use a release

A release needs neither Git nor .NET. Make a folder for your server, and from the
[latest release](https://github.com/celophi/gareth/releases/latest) download these into it:

- `compose.yaml`
- the `gareth-tools` archive for your computer:

| Computer | Archive |
| --- | --- |
| Windows | `win-x64` |
| Mac with Apple silicon | `osx-arm64` |
| Mac with an Intel processor | `osx-x64` |
| Linux | `linux-x64`, or `linux-arm64` for an ARM computer |

Unpack the archive and move the `gareth-tools` program next to `compose.yaml`. Open a terminal in that folder, and type
`./gareth-tools` wherever this guide says `./gareth`. On Windows, that is `.\gareth-tools`. On a Mac, if it won't open
because it comes from an unidentified developer, run `xattr -d com.apple.quarantine gareth-tools` once.

## 3. Back up the game

Turn on [USB debugging](https://developer.android.com/studio/debug/dev-options) on the phone, plug it in and accept
the question it asks. `adb devices` should list it. The phone does not need to be rooted.

Close the game, then run:

```bash
./gareth backup
```

This saves two files in `data/originals`, where the other commands look for them, and changes nothing on the phone:

- `echoes-of-mana.apk`, the game itself;
- `device-data.zip`, everything it downloaded, about 6 GB.

It takes 10 minutes or more. Then it checks them, and ends with this when nothing is missing:

```
Found the APK and a complete device data backup for 1.13.1 (7542).

The game is backed up. Copy both files to another drive or computer as well: they can't be downloaded again.
```

If it says anything else, **don't uninstall the game**. A copy that fails halfway is deleted, so you can run `backup`
again. If `backup` doesn't work on your phone, [copy the game by hand](#copying-the-game-by-hand). It never writes over an earlier backup: to make another one, name a new folder with `--output`.

### Keep it safe

`data/originals` is inside Gareth's folder, so deleting that folder deletes your backup. **Copy both files to at least
two other places**, such as an external drive and your own private cloud storage, and keep them private. To check a copy later, run
`./gareth verify --originals <folder>`.

> [!CAUTION]
> **Stop here until you have made those copies.** The steps after this can end with the original game
> being uninstalled, and then your backup is the only copy you have.

### What can't be backed up

**The game's private data is not in the backup.** It is in `/data/data/com.square_enix.android_googleplay.EchoesofManaww`,
and holds the original account's identity and the game's settings. The game doesn't allow Android to back it up, so only
a rooted phone can copy it. Gareth doesn't need it, but uninstalling the game deletes it for good.

- **If the phone is not rooted, don't root it for this before you have a backup.** Rooting usually means unlocking the
  bootloader, which erases the whole phone: the game, its assets and the private data you were after.
- **If the phone is already rooted**, you can copy that folder yourself with a root file manager or a root shell.
  `backup` doesn't do it for you. Never share the copy: it holds the account's private key.
- **If it matters to you and the phone is not rooted**, leave the game on that phone and play on another one.

## 4. Choose the server's address

The game has to know your server's address before you install it, so decide now how phones will reach the server:

| To play | The address |
| --- | --- |
| At home, over Wi-Fi | Your computer's address on your network, such as `http://192.168.1.20:8900`. Give the computer a fixed address in your router's settings |
| Anywhere, over the internet | A domain name that points at your server, such as `https://mana.example.com`. [Playing over the internet](#playing-over-the-internet) explains what else it takes |
| On one phone, over a USB cable | `http://127.0.0.1:8900`, exactly like that |

The whole address can be at most 34 characters, so with `https://` and no port, the name can be at most 26. At 33 or fewer, the game also tells the server its player's region, so
daily rewards change at 4 am where the player is. A longer address works, but everyone gets the Americas' day.

## 5. Start the server

```bash
./gareth start --address http://192.168.1.20:8900
```

If your files are somewhere other than `data/originals`, name them with `--apk` and `--device-data`.

The first time, this makes your server's key, unpacks about 7 GB of the game's data into `data/server`, and downloads
what Docker needs. Then it starts the server and checks that it answers:

```
The server is running.
  For phones  http://192.168.1.20:8900
  Dashboard   http://localhost:5107 (only on this computer)
```

Open the dashboard to see the server's status and traffic, the accounts and the requests phones make, and to set the
date the game shows (see [old events](tools.md#old-events)). If `start` warns that the
address does not answer, allow the port through your computer's firewall.

`start` remembers your choices in a file named `.env`, so from now on `./gareth start` is enough. The server
also starts again whenever Docker does, unless you stopped it.

Back up `data/server/keys`: every game you patch trusts only this key.

## 6. Patch the game

```bash
./gareth patch
```

If your server's game date is in the Tower 1 season, use `./gareth patch --bingo-tower 1`. This makes the center
missions on Newbie Bingo sheets 5 and 6 point to Tower 1 quests. The default is Tower 2. Repatch and reinstall the
APK when you switch Tower seasons; this option does not change event release dates.

This makes a copy of the game that connects to your server, in `data/client`, with a name that ends in `_gareth.apk`.

Back up `data/client/apk-signing.pem`. Android accepts an update only when it is signed with the same key, so without it
players have to uninstall the game before they can install your next build.

## 7. Put it on your phone

Turn on USB debugging on the phone, as in step 3, and plug it in.

```bash
./gareth deploy
```

Android won't install your copy over the original game. If the phone has it, `deploy` stops and says so, and the
original has to go first.

> [!CAUTION]
> **The next command deletes the original game, its assets and the original account's data from the phone for good, and `--replace`
> does not check that you have a backup.** Use it only after `backup` or `verify` found yours complete, and you have
> copied it somewhere safe. If you can, leave the original alone and play on another phone.

```bash
./gareth deploy --replace     # uninstalls the original game first
```

You can unplug the phone now, unless you play over USB. Then keep it plugged in, and run `./gareth deploy` again each
time you plug it back in.

Start the game. It downloads its assets from your server, several GB, and starts a new player. Progress from the
original game is not carried over.

To install it on a phone without a computer, copy the APK to the phone and open it there. Android asks you to allow
installing apps from that source.

## Playing over the internet

> [!WARNING]
> **Legal disclaimer: read this first.**
>
> **The owners of this project do not endorse or encourage operating a server illegally.** Check the laws in your
> jurisdiction before you run one, and above all before you let anyone else reach it. A Gareth server hosts *Echoes of
> Mana*'s assets, which belong to their owners. Making them, or a patched copy of the game, available to other people
> may break copyright law or the game's terms where you live.
>
> You alone are responsible for how you use Gareth. Nothing in this guide is legal advice, or permission from the
> game's owners.

> [!CAUTION]
> **Gareth has known security holes. Open it to the internet only for people you trust.**
>
> - **The login check is weak.** Each phone signs its requests with a key of its own, and the server refuses a request
>   that the player's phone didn't sign. But the game makes these keys only 512 bits long, which is short enough to
>   break. Over HTTPS nobody on the way can read the requests, which makes the key much harder to get. Over plain HTTP,
>   someone who watches a player's traffic could work it out and then act as that player.
> - **Cheating is easy.** The phone works out quest results itself. The server checks them against the game's data
>   where it can, but a player who changes their game can still win more than they should.
> - **The limits are rough.** Each address can make only so many requests and accounts, and download 20 GB of the
>   game's assets a day, but someone with many addresses gets around the limits.
> - **Nobody has reviewed Gareth's security.** Expect holes that aren't listed here.
>
> A port you open can be found by anyone, even if you never share the address. If you go ahead, you do so at your own
> risk, never on a computer or network that holds anything important.

Phones away from home can play when your server has an address they can reach. The best one is a domain name with
HTTPS, which keeps others from reading or changing what phones send. Plain HTTP on your public address works too, but
everything then travels unencrypted.

### Hosting on a domain

You need:

- **A computer the internet can reach.** Either a rented server with a public address, Docker and about 20 GB of free
  space, or your own computer, with TCP ports 80 and 443 forwarded to it in your router's settings and allowed through
  its firewall. Some providers share one public address between customers (carrier-grade NAT). If your router's address
  differs from the one a "what is my IP" site shows, yours probably does, and forwarding won't work.
- **A name that points at it**, with at most 26 characters. Add an `A` record for it at your domain's DNS provider. A
  dynamic DNS name works too, if your public address changes from time to time. Without a domain of your own, a name
  from [sslip.io](https://sslip.io) points at the address written in it: `203-0-113-7.sslip.io` is `203.0.113.7`.

On a rented server, do steps 2 to 5 there, with your own files copied to it. Then:

```bash
./gareth start --address https://mana.example.com
./gareth patch
./gareth deploy
```

`start` also runs a proxy that answers on ports 80 and 443. The first time, it gets a certificate for the name from
Let's Encrypt, which takes up to a minute, and it renews it by itself. The server's own port then only answers on this
computer, so there is nothing else to open. `start` prints the proxy on the line under the address:

```
The server is running.
  For phones  https://mana.example.com
  Dashboard   http://localhost:5107 (only on this computer)
  Proxy       Gareth's own, with a certificate for mana.example.com
```

If it warns that the address does not answer, `docker compose logs proxy` says why the certificate failed: usually the
name does not point at this computer yet, or port 80 does not reach it.

To patch on your own computer instead of the server, copy `data/server/keys` from the server and run
`./gareth patch --server https://mana.example.com`. Keep the key private while you move it.

**A proxy or tunnel of your own.** If something else already answers on ports 80 and 443, or you use a tunnel, run
`./gareth start --address https://mana.example.com --own-proxy`. Gareth then runs no proxy, and `start` prints where to
pass requests to: `http://127.0.0.1:8900`. If your proxy runs on another machine, set `GARETH_BIND_ADDRESS` in `.env` to
this computer's network address, and `GARETH_TRUSTED_PROXIES` to the proxy's, then run `start` again. Your proxy must keep the `Host` header and the path exactly as the phone sent
them, repeated slashes included, or the server refuses the phones. Nobody has tried a tunnel yet.

**Moving from `http://` to `https://`.** Run `start` with the new address, then `patch` and `deploy`. The game installs
over the old one, and players keep their data.

### Plain HTTP

Forward TCP port 8900 to the computer instead, and give `start` your public address:

```bash
./gareth start --address http://203.0.113.7:8900
./gareth patch
./gareth deploy
```

### Check it

Turn off Wi-Fi on the phone and open the address with `/maintenance` at the end in its browser. If it downloads a small
file, the server can be reached.

**Before you open your server to the internet:**

- Read the two warnings at the start of this section.
- Forward only ports 80 and 443, or 8900 for plain HTTP. The dashboard, the admin API and the database only answer on
  the computer they run on. Keep it that way. The dashboard only asks for a password if you set
  `GARETH_DASHBOARD_PASSWORD`.
- Every new phone downloads several GB from you. Check your connection's upload speed and data limits.
- Back up the players now and then with `./gareth dump`.
- [Configuration](configuration.md#before-you-let-others-in) says what protects the server, and which limits you can change.

## Later

| To | Do this |
| --- | --- |
| Stop the server | `docker compose down`. Players are kept. Don't add `-v`, which deletes them |
| Start it again | `./gareth start` |
| Back up the players | `./gareth dump`, which saves them in `backups/` while the server runs. Copy that file somewhere safe |
| Put that backup back | `./gareth restore backups/<file> --yes`. This replaces the players the server has now, so it saves them in `backups/` first |
| Update Gareth | `git pull`, or download the new `compose.yaml` and `gareth-tools`. Then `./gareth start`. If the new version needs more of the game's data, `start` reads it from your APK, so keep the APK where it was or in `data/originals`. The release notes say if you need to patch the game again |
| Change the server's address | `./gareth start --address <new address>`, then `patch` and `deploy`. Players keep their data |

## When something goes wrong

| What you see | What to do |
| --- | --- |
| `start` says that Docker could not start the server | Make sure Docker is running. If its message says a port is already in use, another program has it: stop that program, or choose another port with `--port` and in `--address` |
| `start` says that the server does not answer | `docker compose logs server` says why |
| `start` says that the database has another password than the one in `.env` | Someone changed or removed `GARETH_DATABASE_PASSWORD`. Put back the line it had |
| An `https://` address does not answer | `docker compose logs proxy` says why. The name must point at this computer, and ports 80 and 443 must reach it, for the proxy to get a certificate |
| The dashboard says it can't reach the server | Run `./gareth start` again, which sets the key they share |
| The game says it can't connect | Open the server's address with `/maintenance` at the end in the phone's browser. If that fails too, the address, the firewall or the router is the problem, or the cable when you play over USB. If it downloads a small file, the server can be reached: run `patch` and `deploy` again, in case the game was made for another address |
| The address works at home, but not over mobile data | Check that the router forwards TCP port 8900 to this computer. On Linux, the firewall may block outside connections to Docker even though home ones work. If you use `ufw` with the `ufw-docker` rules, run `sudo ufw route allow proto tcp from any to any port 8900` |
| `deploy` says that no phone is connected | Try another cable or port. `adb devices` should list the phone |
| The dashboard shows a phone's requests with status 400 | The server refused them, and `docker compose logs server` says why. `RequestExpired` means that the game's clock and the server's are more than 5 minutes apart: check the server computer's clock, then restart the game. `AccountNotFound` means that the player is not in this server's database |
| `start` says that it needs more of the game's data, and then stops | It could not find your APK. Put it in `data/originals` and run `./gareth start` again. Your players are not changed |
| The server stops as it starts, and its log says that the master data is missing or was built for another version of Gareth | This happens after an update started with `docker compose up` instead of `./gareth start`. Run `./gareth start`, which rebuilds the data from your APK. Your players are not changed |
| The game stops at a black screen after a quest | Open an issue and name the quest |
| The game asks for an item at story battle 1-7 and shows "No items to display" | Restart the game. Players who got this far on an older version of Gareth are given the item they need when they log in |
| The game shows "[S1-" and a number, then "You will be returned to the title screen" | The server refused something the game asked for, such as a quest with no tries left today or an event that has ended. `docker compose logs server` names it in a line that ends `rejected: <reason>` |
| The game shows `ServerError` and returns to the title screen | It asked for something that is [not supported yet](status.md#what-doesnt-work), such as buying spirit crystals |

Still stuck? [Open an issue](https://github.com/celophi/gareth/issues) with what you did and what you saw. Don't attach
the game's files, your keys or your backup.

## Copying the game by hand

You only need this if `backup` doesn't work on your phone. Make the folder the tools look in:

```bash
mkdir -p data/originals     # on Windows: mkdir data\originals
```

#### The APK

Ask the phone where it is:

```bash
adb shell pm path com.square_enix.android_googleplay.EchoesofManaww
```

It answers `package:` and a path that ends in `base.apk`. Copy that file, with your own path in place of this one. If it lists several
files, the game was installed in parts, which Gareth doesn't support.

```bash
adb pull /data/app/.../base.apk data/originals/echoes-of-mana.apk
```

#### The assets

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

You can delete the `UnityCache` folder after the next step.

#### Check them

```bash
./gareth verify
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
