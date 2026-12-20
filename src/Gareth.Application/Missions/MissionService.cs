using Gareth.Application.Players;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Missions;

internal class MissionService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IMissionService
{
    public async Task<IReadOnlyList<MissionProgress>> GetsAsync(string? userId)
    {
        var player = await playerService.GetAsync(userId);
        var missions = player.RefreshMissions(masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return missions;
    }

    public async Task<MissionReceipt> ReceiveAsync(string? userId, IReadOnlyCollection<long> masterMissionIds)
    {
        var player = await playerService.GetAsync(userId);
        var receipt = player.ReceiveMissions(masterMissionIds, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return receipt;
    }

    public async Task<BingoReceipt> ReceiveBingoSheetAsync(string? userId, long masterBingoMissionSheetId)
    {
        var player = await playerService.GetAsync(userId);
        var receipt = player.ReceiveBingoSheet(masterBingoMissionSheetId, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return receipt;
    }

    public async Task<IReadOnlyList<MissionProgress>> TalkAtHomeAsync(string? userId)
    {
        var player = await playerService.GetAsync(userId);
        var missions = player.TalkAtHome(masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return missions;
    }
}
