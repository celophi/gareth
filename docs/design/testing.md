# Testing

```bash
dotnet test                  # everything
dotnet scripts/coverage.cs   # everything, plus the coverage check CI runs. Run this before a pull request
```

None of the tests need the game's files, and CI doesn't have them.

## The kinds of tests

- **Behavioral** (`tests/Gareth.Api.Tests/Behavioral/`). Most tests are here. Each one runs the whole API in memory, with
  only the outside world mocked (the database, game data, clock, randomness), and sends real game requests, signed the
  way a phone signs them. They're the spec for what the game sees. They never mock our own services or repositories,
  because then the code they're meant to check wouldn't run ([BSP0021](../coding-rules.md#bsp0021)). They read the
  answers into models of their own ([BSP0031](../coding-rules.md#bsp0031)).
- **Domain** (`tests/Gareth.Domain.Tests/`). These call the game rules directly. Write one when a rule has a case the
  behavioral tests can't reach well, like the edge of a game day or an exact calculation. Don't repeat what a
  behavioral test already checks. `TestPlayers.With(...)` builds a player from its parts.
- **Application** (`tests/Gareth.Application.Tests/`). Services that aren't behind an endpoint, like `PlayerChanges`, with
  the repositories and providers mocked.
- **Infrastructure** (`tests/Gareth.Infrastructure.Tests/`). Each provider, and the repositories. The MongoDB tests start
  a real `mongo:8.0` container, so they need Docker. Without it they're skipped on your machine, but they fail in CI.
- **API units** (`tests/Gareth.Api.Tests/Unit/`). The game's format checked against known bytes, request signing, and the
  names the dashboard shows.
- **Dashboard** (`tests/Gareth.Tests/`). bUnit tests of each page. They use it the way a person does, through `Screen`:
  `screen.Type("Title", "Maintenance")`, `screen.Press("Add notice")`. They never look things up by CSS class, id or tag
  ([BSP0027](../coding-rules.md#bsp0027)).
- **Tools** (`tests/Gareth.Tools.Tests/`). The tools run on small made-up copies of the game's files.
- **Analyzers** (`tests/Gareth.Analyzers.Tests/`). What each [coding rule](../coding-rules.md) reports and doesn't.

A test project's folders match the project it tests, so the tests of `Providers/Signing/` in `Gareth.Infrastructure` are
in `Providers/Signing/` in `Gareth.Infrastructure.Tests`.

## Behavioral specs

Each route has one spec class, and `GameRoutesSpecification` checks that it does, so you can always find a route's
tests from its name:

- It's named after the route: `QuestStartSpecification` for `QuestStart`. A big one can be split into partial files,
  like `QuestFinishSpecification.Drops.cs`.
- It sits in the folder matching its endpoints' folder: `Behavioral/Quests/` for `Gareth.Api.Quests`. The requests it
  sends and the answers it reads are in the folder of the same name in `TestModels/`.
- Every class with behavioral tests has a name ending in `Specification`, which a test checks. A class that tests
  several routes at once has to be split, one per route.
- Every test starts with the route in words: "Quest start should ...".
- A test of what one route leaves for another goes with the route it calls. "A started battle comes back in user/gets"
  is a `UserGets` test.
- Things no single route owns, like signing or rate limits, go in `Protocol/`, `ErrorHandling/`, `Limits/` or
  `Proxies/`.

A spec's constructor calls `MockSignedRequests()`, which sets up the account, the signer and the clock every signed
request needs, and sets up the mocks it needs. Anything it doesn't mock throws when used, so no test reaches a real
database by accident.

Tests are written as Given, When, Then, and their names say what should happen: "Quest start should refuse a quest
whose tries are used up". The [coding rules](../coding-rules.md#tests) spell out the details.

## Test models

The tests have their own copy of every answer, in `TestModels/`: `TestQuestStartResponseViewModel` for
`QuestStartResponseViewModel`. When the server renames a field, the copy doesn't, so the test fails, as the game would.
Tests that use the server's own view models don't build ([BSP0031](../coding-rules.md#bsp0031)).

- Every field is `required`. When you add a field to an answer, add it to its test model too, and every test that writes
  out that answer then has to say what the field should be.
- Answers are read with `TestJson.Options`, which refuses a field that's missing, one the model doesn't know, and a null
  where the model doesn't expect one.
- Write out the values a test expects. Don't work them out with the server's code.

## No flaky tests

A test that passes on one run and fails on the next is worse than no test, because people learn to ignore it. Most
come from guessing how long something takes, so tests never sleep ([BSP0020](../coding-rules.md#bsp0020)). When code
finishes on its own time, have it signal when it's done, and wait for that:

- A mock completes a `TaskCompletionSource` when it's called, and the test awaits it.
- To make two requests overlap, a mock holds the first one on a `TaskCompletionSource` until the test lets it go.
- A long deadline (`WaitAsync`) is only there so a bug fails the test instead of hanging it.

## Snapshots

- **Wire format.** `WireFormat.txt` lists the JSON name and type of every field the game sends or reads. Renaming one
  breaks the game, so the test fails until you update the snapshot on purpose: run
  `GARETH_UPDATE_SNAPSHOTS=1 dotnet test`, then read the diff.
- **Routes.** [routes.txt](../routes.txt) lists every route. Update it by hand when routes change.

## Tests that need the game's files

A few tests check Gareth against the real game data. They carry the trait `Requires=GameData` and are skipped when the
files aren't there. If you have them, make sure those tests really ran:

```bash
GARETH_REQUIRE_GAME_DATA=1 dotnet test --filter-trait "Requires=GameData"
```

## Coverage

`dotnet scripts/coverage.cs` builds every script, runs every test with coverage, and writes the report to
`artifacts/coverage/index.html`. Add `--open` to open it. It fails if branch coverage is under 90%, overall or in any one
project, and prints each project's number so you can see which.

CI runs the same script on every pull request and push to `master`, and keeps the report as an artifact.
