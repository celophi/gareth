# Gareth

[![Tests and coverage](https://github.com/celophi/gareth/actions/workflows/coverage.yml/badge.svg?branch=master)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Line coverage](https://github.com/celophi/gareth/raw/badges/line-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Branch coverage](https://github.com/celophi/gareth/raw/badges/branch-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)

A game server for the Echoes of Mana Android client (v1.13.1, patched to talk to it), with an operator dashboard.
It is a .NET 10 ASP.NET Core minimal API plus a Blazor Web App, built from the
[blazor-startup-project](https://github.com/celophi/blazor-startup-project) template, and it follows the
template's layering, testing standard and analyzer rules.

## What works

A fresh install plays from the boot sequence through the tutorial, the story quests and the gacha:

| Area | Endpoints |
| --- | --- |
| Maintenance | `GET /maintenance` |
| Gree Game Library (GGL) | `/v1.0/auth/initialize`, `/authorize`, `/x_uid`; `/v1.0/moderate/keywordlist`, `/restriction`, `/filtering/commit`; `/v1.0/payment/balance`, `/refund/balance` |
| Users and title | `api/user/client/id`, `/gets`, `/update`; `api/title/start` |
| Tutorial | `api/tutorial/sets`, `/lottery/sets` |
| Home | `api/home/update`, `api/loginbonus/receive`, `api/mission/gets` |
| Parties | `api/party/gets`, `/sets`, `/multi/gets` |
| Quests | `api/quest/start`, `/finish`, `/supporter/gets` |
| Gacha | `api/lottery/gets`, `/draw` |
| Assets | `GET /assets/...`, the asset bundles the game's own CDN used to serve |
| Web pages | `/web/...`, an empty page for the in-game web views |

Device accounts are created by `initialize`, keyed by the GGL uuid, and the game enrolls a player for one at
`client/id`. Both are stored in MongoDB. [ROADMAP.md](ROADMAP.md) lists what comes next.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker, to run MongoDB locally and for the database tests
- Your own copy of the game: its APK and a backup of its data from a device. See below.

## Running your own server

Gareth does not include any of the game's files. You supply them, and the tools in `src/Gareth.Tools` build
everything the server needs from them. Everything you supply or build goes under `data/`, which git ignores:

| Folder | What goes there |
| --- | --- |
| `data/originals/` | Your APK and device data backup. Copies or symbolic links both work |
| `data/server/keys/` | The private key the server signs its responses with |
| `data/server/master/` | The game's master data tables, as JSON |
| `data/server/cdn/` | The asset bundles the server hosts in place of the game's CDN |
| `data/server/assetpacks/` | The asset packs inside the APK, which the CDN also serves |
| `data/client/` | The key you sign the client with, and the patched APK |

Gareth supports these originals. The tools recognize them by SHA-256, whatever the files are called:

| Version | File | SHA-256 |
| --- | --- | --- |
| 1.13.1 (7542) | `com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542.apk` | `30be8f83251c99dd7ec6aded634ae1f30c2a2dc2faae6b9ec2f33b7ee627f108` |
| 1.13.1 (7542) | `com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542_device-data.zip` | `abb11135ca878b32d0e58981aa76b74d5f11a30ff778e23f0b47b5830367d6ce` |

The APK is the Google Play release for arm64-v8a. The device data backup is a zip of the game's folders on a
device that has downloaded the game's assets: `sdcard/Android/data/com.square_enix.android_googleplay.EchoesofManaww/files/` and
`data/data/com.square_enix.android_googleplay.EchoesofManaww/`. The game's CDN is gone, so that backup is the only source of the asset bundles. The private
storage in it holds the device's original account and key, so keep it private.

```bash
dotnet run --project src/Gareth.Tools -- verify   # check data/originals against the supported versions
dotnet run --project src/Gareth.Tools -- keygen   # make data/server/keys/response-signing.pem
dotnet run --project src/Gareth.Tools -- patch --server http://203.0.113.7:8900   # your server's address
```

`keygen` keeps an existing key unless you pass `--force`. Every client you patch carries the public half of
this key, so a new key means patching every client again.

`patch` builds the client for your server from the original APK. It points the game's server, CDN,
maintenance and GGL addresses at `--server`, swaps in the public half of your response key, turns off the
end-of-service checks and the GGL library's response signature check, and allows plain HTTP. It also
changes Unity's `buildDate`: Unity keeps an extracted copy of the addresses and only extracts it again when
that date changes, so without it a phone that updates from an earlier build would keep the old address.
It then signs the APK, checks that it differs from the original only where a patch says it should, and writes
`data/client/com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542_gareth.apk`. It needs no Java or
Android SDK.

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

Still to come: a `prepare` command that builds the master data and the CDN from your originals. See
[ROADMAP.md](ROADMAP.md).

## Getting started

Start MongoDB, then run the API and the dashboard, each in its own terminal:

```bash
docker compose up -d mongodb          # MongoDB on localhost:27017, data kept in a named volume
dotnet run --project src/Gareth.Api   # game server, http://localhost:8900
dotnet run --project src/Gareth       # dashboard,   http://localhost:5107
```

To play from a phone over USB, patch the client for the phone's own loopback address, then forward that port
to the API:

```bash
dotnet run --project src/Gareth.Tools -- patch --server http://127.0.0.1:8900
adb -s <serial> install data/client/com.square_enix.android_googleplay.EchoesofManaww_1.13.1-7542_gareth.apk
adb -s <serial> reverse tcp:8900 tcp:8900
```

The forward drops whenever the phone is unplugged. To play over Wi-Fi instead, run the API on every
interface with the `lan` profile, allow port 8900 through your firewall, and patch the client for this
computer's address on your network:

```bash
dotnet run --project src/Gareth.Api --launch-profile lan     # http://0.0.0.0:8900
dotnet run --project src/Gareth.Tools -- patch --server http://192.168.1.20:8900
```

Give the computer a fixed address, for example a DHCP reservation on your router, since the address is
patched into the client. A client signed with the same key installs over the other one and keeps its data.
The `lan` profile also exposes the admin API to your network, behind `Admin:ApiKey`.

### Settings

| Setting | Project | Meaning |
| --- | --- | --- |
| `ConnectionStrings:Gareth` | Api | MongoDB URL; its path names the database (default `mongodb://localhost:27017/gareth`) |
| `Signing:PrivateKeyPath` | Api | PEM private key that signs game responses, made by `keygen`. A relative path is resolved from the project folder |
| `Game:ServerHash` | Api | Value of `x-server-hash` (default `gareth`) |
| `Game:CatalogHash` | Api | Sent as `x-asset-hash` when set: the remote asset catalog clients should load. Leave empty until the server hosts assets |
| `MasterData:Directory` | Api | The master data tables (default `data/server/master`) |
| `Cdn:Directory`, `Cdn:ApkPackDirectory` | Api | The hosted asset bundles and the APK's asset packs (defaults `data/server/cdn` and `data/server/assetpacks`) |
| `Maintenance:Enabled`, `:Start`, `:End`, `:Region` | Api | The maintenance notice |
| `Ggl:AppId` | Api | `x_app_id` returned with the x_uid |
| `Admin:ApiKey` | Api | Key the admin endpoints require in `X-Admin-Key`. Empty refuses every admin call |
| `Api:BaseUrl`, `Api:AdminKey` | Dashboard | Where the API is, and the admin key to send |

The development values live in each project's `appsettings.Development.json`. Set them per environment with
environment variables, for example `Admin__ApiKey`.

## How the code is organised

The domain is modelled with domain-driven design as Evans describes it
([ADR 0009](docs/adr/0009-domain-driven-design.md)). The terms are defined in [docs/glossary.md](docs/glossary.md).

- **User interface:** the dashboard (`Gareth`) and the endpoints (`Gareth.Api`). The API is also the
  anti-corruption layer: it turns the client's wire format into calls on application services, and domain
  objects into view models ([ADR 0005](docs/adr/0005-game-protocol-at-the-api-edge.md)).
  - `Protocol/` has the codecs, `GameRequest<T>`, `GameResult` and the middleware.
  - `Ggl/` has the Gree Game Library endpoints.
  - `Users/`, `Titles/` and `Maintenance/` have the game endpoints.
  - `Admin/` serves the dashboard.
- **Domain** (`Gareth.Domain`) is organised by bounded context:
  - `SharedKernel/`: `AccountNumber`, and the domain errors (`GameException`, `GameErrorType`).
  - `Identity/`: the `DeviceAccount` aggregate and its value objects (`GglUuid`, `XUid`, `DevicePublicKey`).
  - `Players/`: the `Player` aggregate and its value objects (`UserId`, `PlayerProfile`, `UserStatus`).
  - `Operations/`: the request log and account overviews for operators.

  Each module has its aggregates, its value objects, one repository interface per aggregate root, and a thin
  application service (`IdentityService`, `PlayerService` and so on) that coordinates them.
- **Infrastructure** (`Gareth.Infrastructure`) implements the repositories and wraps everything outside the
  process in providers. Providers are the seams behavioral tests mock:
  - MongoDB ([ADR 0008](docs/adr/0008-mongodb-persistence.md)), with one document per aggregate;
  - the RSA response signer;
  - the in-memory request log;
  - id generation and the clock (`IGuidProvider`, `TimeProvider`).

The dashboard (`Gareth`) has three pages, Status, Accounts and Requests. It reads the key-protected admin API
([ADR 0007](docs/adr/0007-dashboard-and-admin-api.md)) and is built to WCAG 2.2 AA practice.

## Testing

```bash
dotnet test
```

The testing standard is the template's ([ADR 0002](docs/adr/0002-behavioral-testing.md),
[ADR 0003](docs/adr/0003-testing-pyramid.md)):

- `tests/Gareth.Api.Tests/Behavioral/` has one specification per endpoint. Each one runs the whole API in
  memory with only providers mocked, and sends real encoded game bodies.
- `tests/Gareth.Api.Tests/Unit/` covers:
  - the codecs, checked against golden bytes;
  - OAuth header parsing;
  - each provider. The MongoDB provider's tests start a `mongo:8.0` container with Testcontainers, so
    `dotnet test` needs Docker.
- `tests/Gareth.Tests/` has bUnit tests of each dashboard page and the main layout, including accessibility
  markup, and unit tests of the API client. `Host/` runs the whole dashboard in memory, with the API client
  stubbed, to check routing and the not found page.

Every test is written as `Given`, `When` and `Then` steps, enforced by [BSP0004](docs/analyzers/BSP0004.md).

### Coverage

```bash
dotnet scripts/coverage.cs          # run every test with coverage, then print line and branch coverage
dotnet scripts/coverage.cs --open   # the same, then open the HTML report
```

The script is a .NET 10 file-based app, so it runs the same way on Windows, macOS and Linux with only the
SDK. On macOS and Linux, `./scripts/coverage.cs` also works.

The script restores the local tools and runs `dotnet test --coverage`. It then merges each test project's
Cobertura file with ReportGenerator into `artifacts/coverage/`:

- `index.html` is the report. It marks every uncovered line and branch.
- `Summary.txt` and `SummaryGithub.md` hold the totals for each assembly and class.
- `Cobertura.xml` is the merged data, for other tools.

The script fails, with exit code 3, when branch coverage is below 90%. A failing test fails it first, with
the test run's exit code. The minimum is `MinimumBranchCoverage` in the script.

GitHub Actions runs the script on every pull request and every push to `master`
([`.github/workflows/coverage.yml`](.github/workflows/coverage.yml)). Each run shows the coverage summary and
keeps the HTML report as the `coverage-report` artifact for 14 days. After a push to `master` passes, the
workflow publishes the line and branch coverage badges to the `badges` branch, which the badges at the top
of this README show. The script writes the same badges to `artifacts/coverage/badges/` locally.

[`tests/CodeCoverage.xml`](tests/CodeCoverage.xml) says which assemblies are measured. See
[ADR 0010](docs/adr/0010-code-coverage.md).

## Coding rules

The Roslyn analyzers in `src/Gareth.Analyzers` run on every build, and every rule is an error. The first five
come from the template; the provider rule is Gareth's own:

- async method names end in `Async`;
- one top-level type per file, and the file is named after it;
- tests are written as Given, When and Then steps;
- no comments;
- in production code, the clock, randomness, new GUIDs and files only through providers: `TimeProvider`,
  `IGuidProvider`, `IRandomProvider` or a file provider. Code in a `Providers` namespace is where they belong.

The rule IDs keep the template's `BSP` prefix, so the rules stay comparable with the template. See
[docs/analyzers](docs/analyzers/README.md) and [ADR 0004](docs/adr/0004-roslyn-analyzers.md).

The SDK's own analyzers also run, and any warning fails the build
([ADR 0011](docs/adr/0011-sdk-analyzers-and-provider-only-apis.md)):

- the recommended code analysis rules, with the ones we don't follow turned off in `.editorconfig`;
- the `.editorconfig` style rules, including unused private members and values that are never read.

## Structure

```
Gareth.slnx                     Solution file
Directory.Build.props           Adds the analyzers to every project
global.json                     SDK version and test runner
.github/workflows/coverage.yml  CI: tests, coverage report and the coverage gate
dotnet-tools.json               Local tools (ReportGenerator)
scripts/coverage.cs             Runs the tests with coverage and builds the report
compose.yaml                    Local MongoDB
data/                           Your originals and what the tools build from them (git-ignored)
ROADMAP.md                      What is ported and what is next
docs/adr/                       Architecture Decision Records
docs/glossary.md                The ubiquitous language
docs/analyzers/                 Analyzer rules
src/Gareth/                     Blazor dashboard
src/Gareth.Api/                 Game server: protocol, endpoints, view models, admin API
src/Gareth.Domain/              Domain, by bounded context: aggregates, value objects, repositories, application services
src/Gareth.Infrastructure/      Repositories and providers (MongoDB, signing, request log)
src/Gareth.Shared/              Contracts shared by the dashboard and the API
src/Gareth.Analyzers/           Roslyn analyzers that enforce the coding rules
src/Gareth.Tools/               Command line tools for operators: verify the originals, make the keys, patch the client
tests/Gareth.Testing/           Test steps and helpers shared by every test project
tests/Gareth.Tests/             Dashboard tests (bUnit) and API client unit tests
tests/Gareth.Api.Tests/         API behavioral and unit tests
tests/Gareth.Analyzers.Tests/   Analyzer unit tests
tests/Gareth.Tools.Tests/       Operator tool tests
tests/CodeCoverage.xml          Which assemblies coverage measures
```
