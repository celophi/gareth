# Gareth

[![Tests and coverage](https://github.com/celophi/gareth/actions/workflows/coverage.yml/badge.svg?branch=master)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Line coverage](https://github.com/celophi/gareth/raw/badges/line-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)
[![Branch coverage](https://github.com/celophi/gareth/raw/badges/branch-coverage.svg)](https://github.com/celophi/gareth/actions/workflows/coverage.yml?query=branch%3Amaster)

A game server for the Echoes of Mana Android client (v1.13.1, patched to talk to it), with an operator dashboard.
It is a .NET 10 ASP.NET Core minimal API plus a Blazor Web App, built from the
[blazor-startup-project](https://github.com/celophi/blazor-startup-project) template, and it follows the
template's layering, testing standard and analyzer rules.

The protocol research lives one folder up, outside this repository:

- `../API_SPEC.md`: the call flow and every endpoint.
- `../PROTOCOL.md`: the wire format.
- `../PATCHES.md`: the client patches.
- `../server/server.py`: the Python test server that this one replaces.

## What works

The boot sequence of a fresh install, up to the tutorial's gender and name screen (`../API_SPEC.md` §1.1,
steps 1 to 9):

| # | Endpoint | Transport |
| --- | --- | --- |
| 1 | `GET /maintenance` | maintenance keystream |
| 2 | `POST /v1.0/auth/initialize`, `/v1.0/auth/authorize` | GGL JSON |
| 3 | `GET /v1.0/auth/x_uid` | GGL JSON |
| 4 | `POST api/user/client/id` | game codec, signed |
| 5 | `GET /v1.0/moderate/keywordlist` | GGL JSON |
| 6 | `POST api/title/start` | game codec, signed |
| 7 | `POST api/user/gets` | game codec, signed |
| 8 | `GET /v1.0/payment/balance`, `/v1.0/payment/refund/balance` | GGL JSON |
| 9 | `GET /v1.0/moderate/restriction`, `POST /v1.0/moderate/filtering/commit` | GGL JSON |

Device accounts are created by `initialize`, keyed by the GGL uuid, and the game enrolls a player for one at `client/id`. Both are stored in MongoDB. They keep the same `x_uid`
and `userId` across restarts. [ROADMAP.md](ROADMAP.md) lists what comes next.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker, to run MongoDB locally and for the database tests
- The RSA private key whose public half is patched into the client. In development this is
  `../server/keys/wfs_sim_key.pem`. Keys are never committed (`.gitignore` excludes `*.pem`).

## Getting started

Start MongoDB, then run the API and the dashboard, each in its own terminal:

```bash
docker compose up -d mongodb          # MongoDB on localhost:27017, data kept in a named volume
dotnet run --project src/Gareth.Api   # game server, http://localhost:8900
dotnet run --project src/Gareth       # dashboard,   http://localhost:5107
```

Point a phone at the API through USB, the same way as for the Python server. The patched client dials port
8899:

```bash
adb -s <serial> reverse tcp:8899 tcp:8900
```

The Python server must not be listening on 8900 at the same time.

### Settings

| Setting | Project | Meaning |
| --- | --- | --- |
| `ConnectionStrings:Gareth` | Api | MongoDB URL; its path names the database (default `mongodb://localhost:27017/gareth`) |
| `Signing:PrivateKeyPath` | Api | PEM private key that signs game responses. A relative path is resolved from the project folder |
| `Game:ServerHash` | Api | Value of `x-server-hash` (default `gareth`) |
| `Game:CatalogHash` | Api | Sent as `x-asset-hash` when set: the remote asset catalog clients should load. Leave empty until the server hosts assets |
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
  - the codecs, checked against golden bytes from the Python reference codec;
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
ROADMAP.md                      What is ported from server.py and what is next
docs/adr/                       Architecture Decision Records
docs/glossary.md                The ubiquitous language
docs/analyzers/                 Analyzer rules
src/Gareth/                     Blazor dashboard
src/Gareth.Api/                 Game server: protocol, endpoints, view models, admin API
src/Gareth.Domain/              Domain, by bounded context: aggregates, value objects, repositories, application services
src/Gareth.Infrastructure/      Repositories and providers (MongoDB, signing, request log)
src/Gareth.Shared/              Contracts shared by the dashboard and the API
src/Gareth.Analyzers/           Roslyn analyzers that enforce the coding rules
tests/Gareth.Testing/           Test steps and helpers shared by every test project
tests/Gareth.Tests/             Dashboard tests (bUnit) and API client unit tests
tests/Gareth.Api.Tests/         API behavioral and unit tests
tests/Gareth.Analyzers.Tests/   Analyzer unit tests
tests/CodeCoverage.xml          Which assemblies coverage measures
```
