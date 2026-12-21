using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Rankings;

namespace Gareth.Domain.Quests;

public sealed record QuestFinishOutcome(
    Player Player,
    QuestChapterView QuestChapter,
    bool IsFirstCleared,
    int UserExp,
    int UnitExp,
    int Lucre,
    IReadOnlyList<QuestRewardMasterInfo> ClearRewards,
    GrantedRewards Granted,
    IReadOnlyList<long> DropRewardIds,
    IReadOnlyList<CharacterRecord> GrownCharacters,
    IReadOnlyList<long> NewQuestMissionIds)
{
    public long MasterMemoryGemId { get; init; }

    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public IReadOnlyList<long> TowerClearRewardIds { get; init; } = [];

    public AbyssRecord? Abyss { get; init; }

    public IReadOnlyList<long> AbyssClearRewardIds { get; init; } = [];

    public IReadOnlyList<QuestPartyMember> PartyMembers { get; init; } = [];

    public IReadOnlyList<EpisodeTicket> Tickets { get; init; } = [];

    public RankingSubmission? Ranking { get; init; }
}
