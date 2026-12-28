using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Players;

namespace Gareth.Api.Tutorials;

public static class TutorialEndpoints
{
    public static IEndpointRouteBuilder MapTutorialEndpoints(this IEndpointRouteBuilder app)
    {
        var tutorial = app.MapGameGroup("/tutorial").WithTags("Tutorial");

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
            httpRequest.PlayerId(),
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
        var choice = await playerService.GrantTutorialCharacterAsync(
            httpRequest.PlayerId(), request.Payload.MasterCharacterId);

        var reward = RewardStructViewModel.Empty.WithGranted([choice.Character], choice.OwnedWeapons);

        return new GameResult(new TutorialLotterySetsResponseViewModel(0, reward));
    }
}
