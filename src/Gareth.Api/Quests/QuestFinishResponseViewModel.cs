using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Quests;

public sealed record QuestFinishResponseViewModel
{
    public int Code { get; init; }

    public IReadOnlyList<long> ClearQuestMissionIds { get; init; } = [];

    public int ClearTimeRank { get; init; }

    public bool IsClearTimeRankUp { get; init; }

    public bool IsFirstCleared { get; init; }

    public int UserExp { get; init; }

    public int CharacterExp { get; init; }

    public int WeaponExp { get; init; }

    public int UnitExp { get; init; }

    public int Lucre { get; init; }

    public IReadOnlyList<long> ClearRewardIds { get; init; } = [];

    public long MasterMemoryGemId { get; init; }

    public IReadOnlyList<long> DropRewardIds { get; init; } = [];

    public IReadOnlyList<long> TowerClearRewardIds { get; init; } = [];

    public IReadOnlyList<long> AbyssClearRewardIds { get; init; } = [];

    public int BonusNormalEventPoint { get; init; }

    public int BonusHardEventPoint { get; init; }

    public int SpecialBonusNormalEventPoint { get; init; }

    public int SpecialBonusHardEventPoint { get; init; }

    public IReadOnlyList<QuestPartyCharacterStructViewModel> PartyCharacters { get; init; } = [];

    public QuestFinishRankingStructViewModel Ranking { get; init; } = new();

    public QuestFinishAbyssStructViewModel Abyss { get; init; } = new();

    public required UserStatusViewModel UserStatus { get; init; }

    public required QuestChapterStructViewModel QuestChapter { get; init; }

    public IReadOnlyList<MissionStructViewModel> Missions { get; init; } = [];

    public RewardStructViewModel Reward { get; init; } = RewardStructViewModel.Empty;

    public IReadOnlyList<QuestEpisodeTicketStructViewModel> Tickets { get; init; } = [];
}
