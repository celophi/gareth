using Gareth.Application.Friends;
using Gareth.Domain.Quests;

namespace Gareth.Application.Quests;

public sealed record ResumableQuest(QuestBattle Battle, long MasterQuestEpisodeId, IReadOnlyList<FriendHelper> Helpers);
