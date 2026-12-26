using Gareth.Domain.Missions;
using Gareth.Domain.Players;

namespace Gareth.Application.Missions;

public interface IMissionService
{
    Task<IReadOnlyList<MissionProgress>> GetsAsync(UserId userId);

    Task<MissionReceipt> ReceiveAsync(UserId userId, IReadOnlyCollection<long> masterMissionIds);

    Task<BingoReceipt> ReceiveBingoSheetAsync(UserId userId, long masterBingoMissionSheetId);

    Task<IReadOnlyList<MissionProgress>> TalkAtHomeAsync(UserId userId);

    Task<IReadOnlyList<MissionProgress>> OpenEmailRegistrationAsync(UserId userId);
}
