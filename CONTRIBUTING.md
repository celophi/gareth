# Contributing

Bug reports, fixes and features are all welcome. For anything big, open an issue first, so we can agree on the approach
before you put work into it.

**Never put the game's files in an issue, a pull request or the repository.** That includes APKs, asset bundles, data
tables, keys and device backups. Describe what's in them instead, or build a small made-up one in a test, like the
tools' tests do.

By sending a change you agree to license it under the [AGPL-3.0](LICENSE), like the rest of Gareth.

## Before you start

- [Architecture](docs/design/architecture.md) and [where code goes](docs/design/code.md) explain how the code is laid
  out. The rest of the [design docs](docs/design/README.md) cover requests, signing in, data and time.
- Use the game's own words, which are in the [glossary](docs/glossary.md). When you add a name, such as an item's, read it
  in the game and say in the pull request which screen it's on.
- Every number the game uses comes from the game's own data or from what the game sends. If you're not sure how the
  original game behaved, say so in the pull request instead of guessing. The rules that ran only on
  the original servers, and the evidence for each, are in
  [Accuracy compared with the original game](docs/original-game-accuracy.md).

## Run it from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker.

To play against your build, put your APK and device backup in `data/originals` as
[getting started](docs/getting-started.md) describes, and build the server's data:

```bash
./gareth verify
./gareth keygen
./gareth prepare
```

Then start MongoDB, the API and the dashboard, each in its own terminal:

```bash
docker compose up -d mongodb          # localhost:27017
dotnet run --project src/Gareth.Api   # game server, http://localhost:8900
dotnet run --project src/Gareth       # dashboard,   http://localhost:5107
```

The API only answers this computer, so play over USB with `adb reverse tcp:8900 tcp:8900`, or start it with
`--launch-profile lan` to play over Wi-Fi.

`./gareth start` runs your working copy in Docker instead. Stop the two projects first, since they use the same ports.

## Before a pull request

```bash
dotnet scripts/coverage.cs
```

That's what CI runs. It builds everything, runs every test, and checks branch coverage is at least 90% in every
project. [Testing](docs/design/testing.md) explains the kinds of tests and where yours goes.

The build enforces the [coding rules](docs/coding-rules.md). A broken rule is a build error that links to it.

## Versions and releases

The server, the dashboard and the tools share one version, taken from the release's git tag. A build from source calls
itself `0.0.0-dev`.

Until 1.0.0, a **0.x.0** release adds features or needs operators to do something, which the release notes say. A
**0.x.y** release only fixes things.

For maintainers: pushing a tag like `v0.13.0` runs the [release workflow](.github/workflows/release.yml), which tests,
builds the tools for each platform, publishes the Docker images and creates the GitHub release. A tag like
`v0.13.0-beta.1` makes a prerelease.
