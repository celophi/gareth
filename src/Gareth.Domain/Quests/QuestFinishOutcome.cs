using Gareth.Domain.Abysses;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Rankings;

namespace Gareth.Domain.Quests;

public sealed record QuestFinishOutcome(
    UserId UserId,
    UserStatus Status,
    QuestChapterView QuestChapter,
    bool IsFirstCleared,
    int UserExp,
    int UnitExp,
    int Lucre,
    IReadOnlyList<QuestRewardMasterInfo> ClearRewards,
    GrantedRewards Granted,
    IReadOnlyList<long> DropRewardIds,
    IReadOnlyList<CharacterView> GrownCharacters,
    IReadOnlyList<long> NewQuestMissionIds) : IReportsMissions<QuestFinishOutcome>
{
    public long MasterMemoryGemId { get; init; }

    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public QuestFinishOutcome WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };

    public IReadOnlyList<long> TowerClearRewardIds { get; init; } = [];

    public AbyssRecord? Abyss { get; init; }

    public IReadOnlyList<long> AbyssClearRewardIds { get; init; } = [];

    public IReadOnlyList<QuestPartyMember> PartyMembers { get; init; } = [];

    public IReadOnlyList<EpisodeTicket> Tickets { get; init; } = [];

    public RankingSubmission? Ranking { get; init; }

    public RankingEntrant? RankingEntrant { get; init; }

    public OwnedWeapons OwnedWeapons { get; init; } = OwnedWeapons.None;

    public BondGrowth Bonds { get; init; } = BondGrowth.None;

    public int ClearTimeRank { get; init; }

    public bool IsClearTimeRankUp { get; init; }

    public EventPointBonus EventPoints { get; init; } = EventPointBonus.None;

    public string CoopRoomId { get; init; } = string.Empty;
}
