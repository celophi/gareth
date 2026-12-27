using Gareth.Application.Quests;
using Gareth.Domain.Coop;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;

namespace Gareth.Application.Coop;

public interface ICoopService
{
    Task<CoopRoom> OpenAsync(UserId userId, CoopRoomOpening opening, bool isCoopOn);

    Task<IReadOnlyList<CoopRoom>> ListAsync(UserId userId, long? masterQuestChapterId);

    Task<CoopRoom> JoinAsync(UserId userId, int number);

    Task<CoopRoom> UpdateAsync(UserId userId, string? roomId, CoopRoomChange change);

    Task<QuestStartOutcome> StartAsync(UserId userId, QuestStart start, bool chargesStamina);

    Task<CoopFinishOutcome> FinishAsync(UserId userId, QuestPlay play);
}
