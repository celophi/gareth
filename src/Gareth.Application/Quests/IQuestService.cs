using Gareth.Domain.Players;
using Gareth.Domain.Quests;

namespace Gareth.Application.Quests;

public interface IQuestService
{
    Task<QuestStartOutcome> StartAsync(UserId userId, QuestStart start, bool chargesStamina);

    Task<QuestContinueOutcome> ContinueAsync(UserId userId);

    Task CancelAsync(UserId userId);

    Task<QuestFinishOutcome> FinishAsync(UserId userId, QuestPlay play);

    IReadOnlyList<QuestChapterView> ChaptersOf(Player player);

    Task<ResumableQuest?> ResumableOfAsync(Player player);
}
