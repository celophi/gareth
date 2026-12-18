using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Players;

namespace Gareth.Api.Tutorial;

public static class TutorialEndpoints
{
    public static IEndpointRouteBuilder MapTutorialEndpoints(this IEndpointRouteBuilder app)
    {
        var tutorial = app.MapGroup("/api/tutorial").WithTags("Tutorial");

        tutorial.MapPost("/sets", SetTutorialsAsync).WithName("TutorialSets");
        tutorial.MapPost("/lottery/sets", SetTutorialLotteryAsync).WithName("TutorialLotterySets");

        return tutorial;
    }

    private static async Task<GameResult> SetTutorialsAsync(
        GameRequest<TutorialSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var received = request.Payload.Tutorials ?? [];
        var rewards = await playerService.CompleteTutorialsAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            received.Select(tutorial => tutorial.MasterTutorialId));

        return new GameResult(new TutorialSetsResponseViewModel(
            0,
            [.. received.Select(tutorial => new TutorialStructViewModel(tutorial.MasterTutorialId))],
            RewardStructViewModel.Empty.WithRewards(rewards)));
    }

    private static async Task<GameResult> SetTutorialLotteryAsync(
        GameRequest<TutorialLotterySetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var granted = await playerService.GrantTutorialCharacterAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterCharacterId);
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        var reward = RewardStructViewModel.Empty.WithGranted(
            [CharacterStructViewModel.From(granted)],
            [.. playerService.WeaponsOf(player).Select(weapon => new WeaponStructViewModel(
                weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
            [.. playerService.WeaponLevelsOf(player).Select(level => new WeaponLevelStructViewModel(
                level.WeaponType, level.Exp, level.Level))]);

        return new GameResult(new TutorialLotterySetsResponseViewModel(0, reward));
    }
}
