# Getting started

This guide takes you from your own copy of the game to a phone playing on your own server, at home or over the
internet. You copy the game's files off a phone, then run three commands: `start` builds the server's data and starts
the server, `patch` makes a copy of the game that connects to it, and `deploy` installs that on a phone.

Copying files takes most of the time. The commands take minutes.

## 1. Requirements

- **A phone that still has the game's last update, in English, with its assets downloaded.** Don't uninstall the game:
  that deletes the assets, and the game's own servers can't send them again. A backup you made of them earlier works
  too.
- **The game's APK**, version 1.13.1 (7542). Step 3 copies it off the phone.
- **A computer** with Windows, macOS or Linux, and about 20 GB of free space.
- **[Docker](https://docs.docker.com/get-started/get-docker/)**, with Docker Compose. Docker Desktop includes it.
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

Keep this zip somewhere safe. It can't be downloaded again. You can delete the `UnityCache` folder after the next step.

### Check them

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

## 4. Choose the server's address

The game has to know your server's address before you install it, so decide now how phones will reach the server:

| To play | The address |
| --- | --- |
| At home, over Wi-Fi | Your computer's address on your network, such as `http://192.168.1.20:8900`. Give the computer a fixed address in your router's settings |
| Anywhere, over the internet | Your public address or a name of your own, such as `http://203.0.113.7:8900` or `http://mana.example.com:8900`. [Playing over the internet](#playing-over-the-internet) explains what else it takes |
| On one phone, over a USB cable | `http://127.0.0.1:8900`, exactly like that |

The whole address can be at most 34 characters.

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

Open the dashboard to see the server's status, the accounts and the requests phones make. If `start` warns that the
address does not answer, allow the port through your computer's firewall.

`start` remembers your choices in a file named `.env`, so from now on `./gareth start` is enough. The server
also starts again whenever Docker does, unless you stopped it.

Back up `data/server/keys`: every game you patch trusts only this key.

## 6. Patch the game

```bash
./gareth patch
```

This makes a copy of the game that connects to your server, in `data/client`, with a name that ends in `_gareth.apk`.

Back up `data/client/apk-signing.pem`. Android accepts an update only when it is signed with the same key, so without it
players have to uninstall the game before they can install your next build.

## 7. Put it on your phone

Turn on USB debugging on the phone, as in step 3, and plug it in.

```bash
./gareth deploy
```

Android won't install your copy over the original game. If the phone has it, `deploy` stops and says so, and the
original has to go first. **Uninstalling it deletes its assets. Do it only after `verify` found your backup
complete.** Then run:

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
> **Gareth is not safe to open to the internet. It has serious, known security holes.**
>
> - **There is no login check.** The server believes whatever player number a request gives it, and the numbers are easy
>   to guess. Anyone who finds your server can act as any player on it.
> - **Cheating is trivial.** The server believes the quest results it is sent.
> - **Nothing is encrypted.** Everything travels over plain HTTP, so others on the way can read it and change it.
> - **Nothing limits what visitors do.** Anyone can create accounts, download the game's assets from you, or send
>   requests until your server, your disk or your connection is overloaded.
> - **The admin API is on the same port as the game.** A single key protects it.
> - **Nobody has reviewed Gareth's security.** Expect holes that aren't listed here.
>
> A port you open can be found by anyone, even if you never share the address. If you go ahead, you do so at your own
> risk: open it only for as long as you play, never on a computer or network that holds anything important, and run
> `docker compose down` and remove the port forward afterwards.

Phones away from home can play when your server has an address they can reach. I have been able to do this with my own phone and server at home, but there could still be issues that I've missed. Fair warning.

There are two ways to get such an address:

- **Your own computer.** In your router's settings, forward TCP port 8900 to the computer, and allow it through the
  computer's firewall. Your public address is the one your router shows for its internet connection. If it changes from
  time to time, use a dynamic DNS name instead, so that you don't have to patch the game again. Some providers share
  one public address between customers (carrier-grade NAT). If your router's address differs from the one a "what is my
  IP" site shows, yours probably does, and forwarding won't work.
- **A rented server** with a public address. It needs Docker and about 20 GB of free space. Do steps 2 to 5 there, with
  your own files copied to it. To patch on your own computer instead, copy `data/server/keys` from the server and run
  `./gareth patch --server <address>`. Keep the key private while you move it.

Give `start` that address, then patch and deploy as above:

```bash
./gareth start --address http://203.0.113.7:8900
./gareth patch
./gareth deploy
```

To check it, turn off Wi-Fi on the phone and open the address with `/maintenance` at the end in its browser. If it
downloads a small file, the server can be reached.

**Before you open your server to the internet:**

- Read the two warnings at the start of this section.
- Forward only the game's port. The dashboard and the database have no password, and only the computer they run on can
  reach them. Keep it that way.
- [Configuration](configuration.md#before-you-let-others-in) says how HTTPS could work, though nobody has tried it yet.
  It would encrypt the connection, but fix none of the other problems.
- Every new phone downloads several GB from you. Check your connection's upload speed and data limits.

## Later

| To | Do this |
| --- | --- |
| Stop the server | `docker compose down`. Players are kept. Don't add `-v`, which deletes them |
| Start it again | `./gareth start` |
| Back up the players | `docker compose exec -T mongodb mongodump --quiet --db gareth --archive=/tmp/players`, then `docker compose cp mongodb:/tmp/players data/players.archive` |
| Put that backup back | `docker compose cp data/players.archive mongodb:/tmp/players`, then `docker compose exec -T mongodb mongorestore --drop --archive=/tmp/players`. This replaces the players the server has now |
| Update Gareth | `git pull`, or download the new `compose.yaml` and `gareth-tools`. Then `./gareth start`. The release notes say if you need to build the data or patch the game again |
| Change the server's address | `./gareth start --address <new address>`, then `patch` and `deploy`. Players keep their data |

## When something goes wrong

| What you see | What to do |
| --- | --- |
| `start` says that Docker could not start the server | Make sure Docker is running. If its message says a port is already in use, another program has it: stop that program, or choose another port with `--port` and in `--address` |
| `start` says that the server does not answer | `docker compose logs server` says why |
| The dashboard says it can't reach the server | Run `./gareth start` again, which sets the key they share |
| The game says it can't connect | Open the server's address with `/maintenance` at the end in the phone's browser. If that fails too, the address, the firewall or the router is the problem, or the cable when you play over USB. If it downloads a small file, the server can be reached: run `patch` and `deploy` again, in case the game was made for another address |
| The address works at home, but not over mobile data | Check that the router forwards TCP port 8900 to this computer. On Linux, the firewall may block outside connections to Docker even though home ones work. If you use `ufw` with the `ufw-docker` rules, run `sudo ufw route allow proto tcp from any to any port 8900` |
| `deploy` says that no phone is connected | Try another cable or port. `adb devices` should list the phone |
| The game stops at a black screen after a quest | A [known limit](../README.md#unsupported) for some chapters |

Still stuck? [Open an issue](https://github.com/celophi/gareth/issues) with what you did and what you saw. Don't attach
the game's files, your keys or your backup.
