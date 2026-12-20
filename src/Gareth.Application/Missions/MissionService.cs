using Gareth.Application.Players;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Missions;

internal class MissionService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IMissionService
{
    public Task<IReadOnlyList<MissionProgress>> GetsAsync(string? userId) =>
        playerChanges.ApplyAsync(userId, player => player.RefreshMissions(masterDataProvider, timeProvider.GetUtcNow()));

    public Task<MissionReceipt> ReceiveAsync(string? userId, IReadOnlyCollection<long> masterMissionIds) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveMissions(masterMissionIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<BingoReceipt> ReceiveBingoSheetAsync(string? userId, long masterBingoMissionSheetId) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveBingoSheet(masterBingoMissionSheetId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<IReadOnlyList<MissionProgress>> TalkAtHomeAsync(string? userId) =>
        playerChanges.ApplyAsync(userId, player => player.TalkAtHome(masterDataProvider, timeProvider.GetUtcNow()));
}
