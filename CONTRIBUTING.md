# Contributing

Bug reports, fixes and features are welcome. For anything large, open an issue first, so we can agree on the approach
before you put work into it.

**Never put the game's files in an issue, a pull request or the repository.** That includes APKs, asset bundles, master
data tables, keys and device backups. Describe what they hold instead, or build a small synthetic one in a test, as the
tools' tests do.

By sending a change you agree to license it under the [AGPL-3.0](LICENSE), like the rest of Gareth.

## Run it from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker, which runs MongoDB and the database tests.

Put your APK and device data backup in `data/originals` as [getting started](docs/getting-started.md) describes, then
build the server's data. You can skip this to work on the code and run the tests: none of them need the game's files.

```bash
./gareth verify
./gareth keygen
./gareth prepare
```

Start MongoDB, then the API and the dashboard, each in its own terminal:

```bash
docker compose up -d mongodb          # localhost:27017, data kept in a named volume
dotnet run --project src/Gareth.Api   # game server, http://localhost:8900
dotnet run --project src/Gareth       # dashboard,   http://localhost:5107
```

The API only answers this computer, so play over USB with `adb reverse tcp:8900 tcp:8900`. To play over Wi-Fi, start it
with `--launch-profile lan`, which also opens the admin API to your network with the development key.

`./gareth start` runs your working copy in Docker instead. Stop the two projects first, because they use the same ports.

## How the code is organised

The domain is modelled with domain-driven design, as Eric Evans describes it. The terms are defined in the [glossary](docs/glossary.md), and the [design docs](docs/design/README.md) walk through how the pieces fit together.

- **User interface:** the dashboard (`Gareth`) and the endpoints (`Gareth.Api`). The API is also the
  anti-corruption layer: it turns the client's wire format into calls on application services, and domain
  objects into view models.
  - `Protocol/` has the codecs, `GameRequest<T>`, `GameResult` and the middleware, which includes the check that refuses
    any request under `/api` that its player's device didn't sign.
  - `Ggl/` has the Gree Game Library endpoints.
  - The other folders, one per feature, such as `Users/`, `Quests/` and `Parties/`, have the game endpoints.
  - Each feature folder has its endpoints and its own request and response view models. A view model that several
    features send, such as `UserStatusStructViewModel`, is in `Protocol/ViewModels/` and ends in `Struct`. A request
    view model turns itself into what the service takes, with a `To…()` method such as `ToParty()`.
  - An endpoint gets the player's id with `httpRequest.PlayerId()`, which parses the header once per request, and
    passes the `UserId` to the service.
  - `Admin/` serves the dashboard.
  - An endpoint calls application services and nothing below them: no game data, repositories or domain services
    ([BSP0019](#bsp0019)).
- **Application** (`Gareth.Application`): one service per module (`PlayerService`, `EquipmentService`,
  `ManaBoardService` and so on). A service loads an aggregate, gathers what it needs, calls one method on it and
  saves it. It holds no game rules: see [where code goes](#where-code-goes).
- **Domain** (`Gareth.Domain`) is organised by bounded context:
  - `SharedKernel/`: `AccountNumber`, and the domain errors (`GameException`, `GameErrorType`).
  - `Identity/`: the `DeviceAccount` aggregate and its value objects (`GglUuid`, `XUid`, `DevicePublicKey`).
  - `Players/`: the `Player` aggregate and its value objects (`UserId`, `PlayerProfile`, `UserStatus`). `Player` is
    split into partial files by topic, such as `Player.Equipments.cs` and `Player.ManaBoards.cs`.
  - One folder for each part of the player's state, holding the part, its records and the classes that do its
    calculations: `Abysses/`, `Characters/` (the roster), `Equipments/` (the armory, and the domain services that roll
    equipment and its options), `Exchanges/`, `Gifts/`, `Inventories/` (the wallet), `LoginBonuses/`, `Lotteries/`,
    `ManaBoards/`, `MemoryGems/`, `Missions/`, `Parties/`, `Quests/` (the quest log and what a quest pays),
    `Staminas/` and `Tutorials/`. A new part gets its own folder, not a place in `Players/`.
  - `Operations/`: the request log for operators.
  - `Providers/`: the interfaces for game data, randomness and ids, and the game data records.

  Each module has its aggregates, its value objects and one repository interface per aggregate root. Members that
  change a player are `internal`, so only `Player`'s own methods can change it.
- **Infrastructure** (`Gareth.Infrastructure`) implements the repositories and wraps everything outside the
  process in providers. Providers are the seams behavioral tests mock:
  - MongoDB, with one document per aggregate;
  - the RSA response signer;
  - the in-memory request log;
  - the in-memory record of the requests received in the last few minutes, so that each is accepted once;
  - id generation and the clock (`IGuidProvider`, `TimeProvider`).

  The game data reader (`MasterDataProvider`) and its interface (`IMasterDataProvider`) are split into partial files by
  topic, such as `MasterDataProvider.Quests.cs`. `PlayerRepository` saves and loads the player through one converter per
  part, in `Repositories/PlayerMapping/`: a part's fields are written by its `With…` method and read back by its
  `…Of` method, so a new field touches only its part's converter and the data model.

The dashboard (`Gareth`) has three pages, Status, Accounts and Requests. It reads the key-protected admin API and is built to WCAG 2.2 AA practice.

```
Gareth.slnx                     Solution file
Directory.Build.props           Adds the analyzers to every project
global.json                     SDK version and test runner
.github/workflows/coverage.yml  Tests, coverage report and the coverage gate
.github/workflows/release.yml   Builds and publishes a release
dotnet-tools.json               Local tools (ReportGenerator)
scripts/coverage.cs             Runs the tests with coverage and builds the report
Dockerfile                      The server and dashboard images
compose.yaml                    Runs the server, the dashboard and MongoDB
data/                           Your originals and what the tools build from them (git-ignored)
docs/                           Guides for operators, the design docs and the glossary
src/Gareth/                     Blazor dashboard
src/Gareth.Api/                 Game server: protocol, endpoints, view models, admin API
src/Gareth.Application/         Application services: load, call the domain, save
src/Gareth.Domain/              Domain, by bounded context: aggregates, value objects, game rules, repository interfaces
src/Gareth.Infrastructure/      Repositories, providers (MongoDB, signing, request log) and the settings helpers
src/Gareth.Shared/              Contracts shared by the dashboard and the API
src/Gareth.Analyzers/           Roslyn analyzers that enforce the coding rules
src/Gareth.Tools/               Command line tools for operators: start a server, patch the client, put it on a phone. `./gareth` runs them
tests/Gareth.Testing/           Test steps and helpers shared by every test project
tests/Gareth.Tests/             Dashboard tests (bUnit) and API client unit tests
tests/Gareth.Api.Tests/         API behavioral and unit tests
tests/Gareth.Domain.Tests/      Game rules, called directly
tests/Gareth.Analyzers.Tests/   Analyzer unit tests
tests/Gareth.Tools.Tests/       Operator tool tests
tests/CodeCoverage.xml          Which assemblies coverage measures
```

### Where code goes

The service gathers and the domain decides. A service loads the player, gathers the game data, the time or a domain
service the rule needs, calls one method on the player and saves:

```csharp
var player = await playerService.GetAsync(userId);
var board = masterDataProvider.ManaBoardPanelsOf(player.CharacterOf(characterId).MasterCharacterId);
var unlock = player.UnlockManaBoardPanels(characterId, masterManaBoardPanelIds, board);
```

`Player` then decides: whether the character's level and rarity are high enough, whether the earlier panels are
unlocked, and whether there are enough crystals. Then it unlocks the panels and spends the crystals.

To tell where a piece of code goes, ask whether it decides something about the game. A requirement, a cost, a cap, a
price, a limit or a reward goes in the domain. A service may only branch to:

- refuse a load that finds nothing, such as `PlayerNotFound`;
- ask something only the database knows, such as whether an imported account number is taken;
- check who is asking, such as a request's signature;
- save only when the result says something changed;
- refuse something Gareth doesn't support yet, before the domain is asked to do it.

The compiler holds the line: a service can't call `player.Items.TrySpend(...)`, because only `Player` can change a
player's items. If a service needs to change a player in a new way, add a method to `Player`.

### Settings

Each section of `appsettings.json` has an options record with a `Section` constant, such as `SigningOptions` for
`Signing`. Defaults live only in `appsettings.json`, so it lists every setting the app reads. The records hold none: a
string starts as `string.Empty`. A required setting gets a data annotation whose message names the setting and says what
to put there. A validator, made by .NET's `[OptionsValidator]` source generator, checks the annotations:

```csharp
public sealed record SigningOptions
{
    public const string Section = "Signing";

    [Required(ErrorMessage = "Set Signing:PrivateKeyPath to the PEM private key that keygen made.")]
    public string PrivateKeyPath { get; init; } = string.Empty;
}

[OptionsValidator]
public sealed partial class SigningOptionsValidator : IValidateOptions<SigningOptions>
{
}
```

Register it with `services.AddSettings<SigningOptions, SigningOptionsValidator>(SigningOptions.Section)`, or
`AddSettings<T>` when nothing needs checking, and take `IOptions<T>` where it's used. `AddSettings` binds the section
and checks it when the app starts, so a missing or wrong setting stops the app with that message instead of failing on
the first request. `ContentPaths.Resolve` turns a relative folder into a full path from the app's folder. Code doesn't
read `IConfiguration` by key: [BSP0009](#bsp0009) stops it.

### What the API serves

Every route the server answers is in [`docs/routes.txt`](docs/routes.txt), with its method and its name. Each
route is named with `.WithName(...)`, such as `QuestStart` for `api/quest/start`. A test checks the list against the
server, so when you add or rename a route, update the file to match.

`initialize` creates a device account, keyed by the GGL uuid, and the game enrolls a player for one at `client/id`.
Both are stored in MongoDB. From then on, every request under `/api`, and `authorize` and `x_uid`, must be signed with the
key the device sent to `initialize`.

## Tests

```bash
dotnet test
```

- `tests/Gareth.Api.Tests/Behavioral/` has one specification per route. Each one runs the whole API in memory with
  only providers mocked, and sends real encoded game bodies, signed by `TestDevice` the way a phone signs them.
  `GameRoutesSpecification` holds them to a few rules, so you can find a route's tests from its name:
  - The specification is named after the route: `QuestStartSpecification` for `QuestStart`. A big one can be split
    into partial files, such as `QuestFinishSpecification.Drops.cs`.
  - It sits in the folder that matches the endpoints' folder in `Gareth.Api`, so `Quests/` for `Gareth.Api.Quests`.
  - Every test in it starts with the route in words: "Quest start should ...".
  - A test of something no one route owns, such as signing or the request limits, goes in a folder that has no
    endpoints in `Gareth.Api`: `Protocol/`, `ErrorHandling/`, `Limits/` or `Proxies/`.

  A test of what one route leaves behind for another belongs to the route it calls. Checking that a started battle
  comes back in `user/gets` is a `UserGets` test. A specification's constructor sets up the account, the response signer and the clock that every signed request
  needs with `MockSignedRequests()`. Any database or signer a specification doesn't mock throws when it is used, so
  no test reaches a real one by accident.
- `tests/Gareth.Api.Tests/Unit/` covers the codecs, checked against golden bytes, the OAuth header parsing, each
  provider and the application services that are not endpoints. The MongoDB provider's tests start a `mongo:8.0`
  container with Testcontainers. Without Docker they are skipped on your machine; in CI they fail instead.
- `Unit/Protocol/WireFormatTests` keeps a snapshot, `WireFormat.txt`, of the JSON name and type of every field the
  game sends or reads. A renamed field breaks the game, so the test fails until you update the snapshot on purpose:
  run `GARETH_UPDATE_SNAPSHOTS=1 dotnet test`, then check the snapshot's diff.
- `tests/Gareth.Domain.Tests/` calls the game rules in `Gareth.Domain` directly, with no web host or database, in
  folders that mirror the domain's. Write one when a rule has a case the specifications don't reach well: a
  boundary such as a game day's reset, a calculation, or a result more precise than the endpoint shows. Don't
  repeat a specification: if an endpoint test already checks the same rule with the same kind of input, that is
  enough. `TestPlayers.With(...)` builds a player from its parts.
- `tests/Gareth.Tests/` has bUnit tests of each dashboard page and the main layout, including accessibility markup, and
  unit tests of the API client. `Host/` runs the whole dashboard in memory, with the API client stubbed.
- `tests/Gareth.Tools.Tests/` runs the tools on small synthetic originals. A few tests also run on your own originals
  when they are in `data/originals`.

Tests that need the game's own files (`data/originals`, or the master data built from them) are skipped when the
files are missing, as they are in CI. They carry the trait `Requires=GameData`. If you have the files, prove those
tests ran:

```bash
GARETH_REQUIRE_GAME_DATA=1 dotnet test --filter-trait "Requires=GameData"
```

With `GARETH_REQUIRE_GAME_DATA=1`, a missing file fails the test instead of skipping it.

A test's display name says what should happen: "`<subject> should <behavior> when <criteria>`". Its method is named
`Test1`, `Test2` and so on, in order ([BSP0010](#bsp0010)).

### Coverage

```bash
dotnet scripts/coverage.cs          # run every test with coverage, then print line and branch coverage
dotnet scripts/coverage.cs --open   # the same, then open the HTML report
```

The script is a .NET 10 file-based app, so it runs the same way on Windows, macOS and Linux with only the
SDK. On macOS and Linux, `./scripts/coverage.cs` also works.

The script restores the local tools, then builds every other script in `scripts/` and `.github/scripts/`, so a script
that breaks a rule fails here and not only in CI. Then it runs `dotnet test --coverage`. It then merges each test project's
Cobertura file with ReportGenerator into `artifacts/coverage/`:

- `index.html` is the report. It marks every uncovered line and branch.
- `Summary.txt` and `SummaryGithub.md` hold the totals for each assembly and class.
- `Cobertura.xml` is the merged data, for other tools.

The script fails, with exit code 3, when branch coverage is below 90%, either over everything or in any one
assembly. It prints each assembly's branch coverage, so you can see which one. A failing test fails it first, with
the test run's exit code. The minimum is `MinimumBranchCoverage` in the script.

GitHub Actions runs the script on every pull request and every push to `master`
([`.github/workflows/coverage.yml`](.github/workflows/coverage.yml)). Each run shows the coverage summary and
keeps the HTML report as the `coverage-report` artifact for 14 days. After a push to `master` passes, the
workflow publishes the line and branch coverage badges to the `badges` branch, which the badges at the top
of this README show. The script writes the same badges to `artifacts/coverage/badges/` locally.

[`tests/CodeCoverage.xml`](tests/CodeCoverage.xml) says which assemblies are measured.

## Coding rules

The analyzers in `src/Gareth.Analyzers` check these rules on every build. Breaking one is an error, and none of them
can be switched off ([BSP0018](#bsp0018)). The SDK's own analyzers and the style rules in `.editorconfig` also run,
and any warning fails the build, including an unused `using` (IDE0005).

### BSP0001

**Asynchronous method names end in `Async`.** It applies to methods that are `async` or return a task or an
`IAsyncEnumerable<T>`, so a missing `await` is easy to see.

### BSP0002

**A file has only one top-level type.** Nested types are fine. `Result` and `Result<T>` are separate types.

### BSP0003

**A file is named after its top-level type.** `Result<T>` goes in `Result{T}.cs`. A partial type can add a suffix, as in
`Book.Validation.cs`.

### BSP0004

**Tests are written as `Given`, `When` and `Then` steps**, directly in the test's body: any number of Given steps,
exactly one When, then one or more Then. Each step is followed by the code that carries it out.

```csharp
Given("a player with no parties");
var player = NewPlayer();

When("I save a party");
player.SaveParty(party);

Then("I expect the player to have that party");
player.Parties.Should().ContainSingle();
```

### BSP0005

**No comments in C# and Razor files.** Nothing checks that a comment is still true. Say it with a name or a test
instead, and put the reason for a change in its commit message.

### BSP0006

**Production code reaches the clock, randomness, new GUIDs and files only through providers:** `TimeProvider`,
`IGuidProvider`, `IRandomProvider` or a file provider. That is what lets the behavioral tests replace them. Only code in
a `Providers` namespace may use them directly.

### BSP0007

**Records are sealed.** Record structs are exempt, and classes don't have to be sealed.

### BSP0008

**No inheritance from our own types.** A class or record may inherit from a framework or library type, such as
`Exception` or `WebApplicationFactory`, but not from one of ours. Share code by composition instead: hold the
shared type in a field, or pass it in. Implementing interfaces is fine.

### BSP0009

**Read settings through options classes.** Don't read `IConfiguration` by key, with its indexer, `GetSection`,
`GetValue`, `Get`, `Bind` or `GetConnectionString`. Bind the section to an options record and take `IOptions<T>`, as
[Settings](#settings) shows, so the setting is checked when the app starts. Tests and generated code are exempt.

### BSP0010

**Tests are numbered from `Test1`, with no gaps.** A class's test methods, in all its partial files, are named
`Test1` to `TestN`, where N is how many tests it has. When you delete a test, renumber the ones after it. The
display name, not the method name, says what the test checks.

### BSP0011

**A test that expects a 400 checks which error it names.** A Then step doesn't check a response for
`HttpStatusCode.BadRequest` or `StatusCodes.Status400BadRequest`. Every refusal is a 400, so a check on the status
alone passes whichever check refused the request. Use `ShouldBeTheFollowingServiceExceptionBadRequestAsync`, which
checks the error's code and message.

### BSP0012

**Endpoints refuse a request by throwing a `GameException`.** They don't answer with `BadRequest`,
`ValidationProblem`, `StatusCode(400)` or `Problem(statusCode: 400)` from `Results` or `TypedResults`. The
exception's handler sends the error code the game knows, and tests can check which error it was
([BSP0011](#bsp0011)).

### BSP0013

**A field that holds a `Mock<T>` ends in `Mock`**, as in `_gameDatabaseProviderMock`.

### BSP0014

**A When step calls the code under test once, and doesn't loop.** Actions that set the scene, such as requests
already sent, go in Given steps, which may loop. In an asynchronous test each awaited call is an action; in a
synchronous test each call to code other than .NET's is, and so is a lambda kept for a Then step to run.

```csharp
Given("2 game requests already sent from one address");
for (var request = 0; request < 2; request++)
{
    await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);
}

When("the address sends one more");
var refused = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);
```

### BSP0015

**A theory's display name ends with a space**, so the first argument of each row finishes the sentence:
`"Get refund balance should return a zero refund balance under entry when requested with "` with
`[InlineData("GET")]`. When the first argument is only a description, name its parameter `_`.

### BSP0016

**A test's display name reads "`<subject> should <behavior>`"**, with any criteria after "when". A theory may stop
after "should " and let its rows give the behavior.

### BSP0017

**Only provider tests use MongoDB directly.** Tests outside a `Providers` namespace don't use the driver, BSON
documents or the serializer. They test through the provider or the repository, and the provider's own tests cover
how data is stored.

### BSP0018

**Our rules can't be switched off.** Every rule is marked not configurable, so `#pragma warning disable`, `<NoWarn>`
and `.editorconfig` have no effect on it, and a `[SuppressMessage]` or `#pragma` that names one is reported. Code
people write can't pass as generated either, because most rules skip generated code: a `.g.cs`, `.generated.cs` or
`.designer.cs` name, an `<auto-generated>` header or a `[GeneratedCode]` attribute outside the build output is
reported. `Directory.Build.props` stops the build of any project the analyzers don't run on. If a rule is wrong for
some code, change the rule.

### BSP0019

**The API goes through application services.** An endpoint, a view model or anything else in `Gareth.Api` doesn't use
the domain's providers (game data, the calendar, randomness, ids), a repository, a domain service, or infrastructure
that only services use. It calls a service, and the service gathers what the domain needs. A view model may still read
a record of game data that a service returned to it, such as a `QuestRewardMasterInfo`. Test projects aren't checked.

```csharp
// BSP0019: 'MapAsync' uses 'IMasterDataProvider', from the domain's providers (game data, calendar, randomness, ids). ...
var chapter = masterData.GetQuestChapter(request.MasterQuestChapterId);
```

Fixed: the service looks the chapter up and returns what the endpoint sends.

## Versions and releases

The server, the dashboard and the tools share one version, which comes from the release's git tag. No file holds it, and
anything built from source calls itself `0.0.0-dev`.

While Gareth is below 1.0.0, anything can change between releases:

- **0.x.0**: new features, or a release that operators have to act on, such as running `prepare` or `patch` again, or
  losing saved players. The release notes say what to do.
- **0.x.y**: fixes that only need an update.

### Publishing a release

For maintainers. Pushing a tag such as `v0.1.0` runs [the release workflow](.github/workflows/release.yml). It runs the
tests, builds and tries the tools on each platform, pushes `gareth-server` and `gareth-dashboard` to the GitHub
container registry, and creates the GitHub release. A tag such as `v0.2.0-beta.1` makes a prerelease and leaves `latest`
where it is.

```bash
git tag v0.1.0
git push origin v0.1.0
```

Pull requests run the same build without publishing. The first time the images are published they are private: make both
packages public in their settings on GitHub, or nobody else can download them.
