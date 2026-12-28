# Where code goes

[Architecture](architecture.md) shows the projects and how they depend on each other. This page is the practical side:
when you add something, where does it go?

## The service gathers, the domain decides

Think of a referee and a ball boy. The service is the ball boy: it fetches the player, the game data, the time,
whatever the rule needs. The player is the referee: it makes the call. Then the service saves the result.

```csharp
public Task<ManaBoardUnlock> UnlockAsync(
    UserId userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem) =>
    playerChanges.ApplyAsync(
        userId,
        player =>
        {
            var board = masterDataProvider.ManaBoardPanelsOf(player.CharacterOf(characterId).MasterCharacterId);

            return player.UnlockManaBoardPanels(
                characterId, masterManaBoardPanelIds, board, useGem, masterDataProvider, timeProvider.GetUtcNow());
        },
        unlock => unlock.UnlockedPanelIds.Count > 0);
```

`playerChanges.ApplyAsync` loads the player, runs the change, and saves it if the last line says something changed. If another request saved the player first, it starts again, up to three times.
`Player` decides whether the character is high enough, whether the earlier panels are open, and whether there are
enough crystals. Then it unlocks the panels and spends them.

So ask: does this code decide something about the game? A requirement, cost, cap, price, limit or reward goes in the
domain. A service only branches to:

- refuse a load that finds nothing, like `PlayerNotFound`;
- ask something only the database knows, like whether an account number is taken;
- check who's asking, like a request's signature;
- save only when something changed;
- refuse something Gareth doesn't support yet.

The compiler helps. Members that change a player are `internal`, so a service can't call `player.Items.TrySpend(...)`.
If a service needs to change a player in a new way, add a method to `Player`.

## The Api

- Each feature has a folder, like `Quests/` or `Friends/`, with its endpoints and its own request and response view
  models. `Ggl/` has the Gree Game Library endpoints, `Admin/` serves the dashboard, and `Protocol/` has the game's
  format and the checks every request goes through.
- A view model that several features send, like `UserStatusStructViewModel`, lives in `Protocol/ViewModels/` and ends in
  `Struct`.
- A request view model turns itself into what the service takes, with a `To…()` method like `ToParty()`.
- The dashboard's requests are plain JSON records. A field that's missing, or `null` where that isn't allowed, is
  refused before the endpoint runs, so a missing amount never counts as zero. If a field can be left out, make it
  nullable and give it a default of `null`, like in `ImportAccountRequestViewModel`. A test checks this for every admin
  route.
- An endpoint gets the player with `httpRequest.PlayerId()`, calls one service once, and maps the answer. It doesn't
  decide anything ([BSP0023](../coding-rules.md#bsp0023)) or reach past the service
  ([BSP0019](../coding-rules.md#bsp0019)). That goes for the dashboard's endpoints too: a notice's longest title is a
  rule, so it's in `Notice`.
- A response view model that takes some work to build has a `From(...)` method. An answer that isn't JSON is an `IResult`
  of its own, like `NoticePageResult` or `DownloadResult`. A page is a Razor component, like `NoticePage.razor`
  ([BSP0028](../coding-rules.md#bsp0028)). The game shows it in a web view that reports an error when anything the page
  asks for fails, so a page has its styles in it and no scripts.
- Every route has a name, `.WithName("QuestStart")`, and is listed in [routes.txt](../routes.txt). A test checks the
  list against the server, so update it when you add or rename a route.
- To refuse a request, throw a `GameException` ([BSP0012](../coding-rules.md#bsp0012)). Only a few error codes keep
  the player on their screen; the rest send them back to the title. Outside the game's own routes a refusal is a 400, or a
  404 for the error types listed in `HttpStatusCodes`.

## The domain

- One folder per part of the player, like `Abysses/`, `Friends/` or `MemoryGems/`. A new part gets its own folder, not a
  place in `Players/`.
- `Player` is split into partial files by topic, like `Player.Equipments.cs`.
- Each aggregate root has one repository interface, and the repository lives in Infrastructure. Nothing else loads or
  saves it, and it only writes the domain object it's given ([BSP0024](../coding-rules.md#bsp0024)).
- A save checks that nobody else saved first ([BSP0030](../coding-rules.md#bsp0030)). See [Data](data.md).
- `Providers/` has the interfaces for the outside world, like randomness and ids. The game data's interface and its
  records are in `Providers/MasterData/`.
- Every game number comes from the game's data or from what the game sends. Don't make one up, and don't add a
  fallback for data the game always has.

## Changing a player from the dashboard

An administrator's edit goes the same way as a request from the game. `Player` has a method that checks it and makes the
change, such as `EditLucre`, and a service saves it through `IPlayerChanges`
([BSP0026](../coding-rules.md#bsp0026)). That way the dashboard can't save a player the
game wouldn't allow.

To replace a whole player, like an account import does, make a `Player` of what you have, let `Player.ReplacedBy` check
it, and save it with `IPlayerChanges.ReplaceAsync`.

`Operations/` in the application is only for showing things to the administrator, such as the list of accounts. It
never changes a player.

## Names

Use the game's own words, in code and on the dashboard: Lucre, not gil or gold. The [glossary](../glossary.md) has them.
If a word isn't there, look at how the game's screens say it, and add it.

The names of the items on an account's page are in `InventoryItemNames`, in the order the page shows them. Which items there
are comes from the game data.

## Infrastructure

- Repositories, and the providers that wrap everything outside the process: MongoDB, the game data files, the response
  signer, the CDN files, the request log, randomness, a player's export file, and the library that cleans a notice's HTML.
  Tests mock the providers.
- `PlayerRepository` saves the player through one converter per part, in `Repositories/PlayerMapping/`. A new field
  touches only its part's converter and the data model. Exported players use the same names, so don't rename a stored
  field: files people have kept would stop working.
- `MasterDataProvider` reads the game data, split into partial files by topic, like `MasterDataProvider.Quests.cs`.
  A new table also needs its layout in `Gareth.Shared/MasterData/MasterTableLayouts.cs`.

## Settings

Each section of `appsettings.json` has an options record with a `Section` constant. Defaults live only in
`appsettings.json`, so it lists every setting. A required setting gets an annotation whose message says what to put
there, and a generated validator checks it:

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
`AddSettings<T>` when nothing needs checking, and take `IOptions<T>`. A missing or wrong setting then stops the app as
it starts, with that message.
