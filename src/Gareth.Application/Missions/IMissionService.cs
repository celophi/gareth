using Gareth.Domain.Missions;

namespace Gareth.Application.Missions;

public interface IMissionService
{
    Task<IReadOnlyList<MissionProgress>> GetsAsync(string? userId);

    Task<MissionReceipt> ReceiveAsync(string? userId, IReadOnlyCollection<long> masterMissionIds);

    Task<BingoReceipt> ReceiveBingoSheetAsync(string? userId, long masterBingoMissionSheetId);

    Task<IReadOnlyList<MissionProgress>> TalkAtHomeAsync(string? userId);
}
