using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Quests;
using Gareth.Application.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiFinishResponseViewModel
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

    public int BonusNormalEventPoint { get; init; }

    public int BonusHardEventPoint { get; init; }

    public int SpecialBonusNormalEventPoint { get; init; }

    public int SpecialBonusHardEventPoint { get; init; }

    public IReadOnlyList<QuestPartyCharacterStructViewModel> PartyCharacters { get; init; } = [];

    public IReadOnlyList<QuestMultiRoomUserStructViewModel> Users { get; init; } = [];

    public required UserStatusStructViewModel UserStatus { get; init; }

    public required QuestChapterStructViewModel QuestChapter { get; init; }

    public IReadOnlyList<MissionStructViewModel> Missions { get; init; } = [];

    public RewardStructViewModel Reward { get; init; } = RewardStructViewModel.Empty;

    public IReadOnlyList<QuestEpisodeTicketStructViewModel> Tickets { get; init; } = [];

    public static QuestMultiFinishResponseViewModel From(CoopFinishOutcome finish)
    {
        var outcome = finish.Quest;

        return new QuestMultiFinishResponseViewModel
        {
            ClearQuestMissionIds = outcome.NewQuestMissionIds,
            ClearTimeRank = outcome.ClearTimeRank,
            IsClearTimeRankUp = outcome.IsClearTimeRankUp,
            IsFirstCleared = outcome.IsFirstCleared,
            UserExp = outcome.UserExp,
            CharacterExp = outcome.UnitExp,
            WeaponExp = outcome.Bonds.WeaponExp,
            UnitExp = outcome.UnitExp,
            Lucre = outcome.Lucre,
            ClearRewardIds = [.. outcome.ClearRewards.Select(reward => reward.MasterRewardId)],
            MasterMemoryGemId = outcome.MasterMemoryGemId,
            DropRewardIds = outcome.DropRewardIds,
            BonusNormalEventPoint = outcome.EventPoints.RankNormal,
            BonusHardEventPoint = outcome.EventPoints.RankHard,
            SpecialBonusNormalEventPoint = outcome.EventPoints.CharacterNormal,
            SpecialBonusHardEventPoint = outcome.EventPoints.CharacterHard,
            PartyCharacters = [.. outcome.PartyMembers.Select(QuestPartyCharacterStructViewModel.From)],
            Users = [.. finish.Mates.Select(QuestMultiRoomUserStructViewModel.From)],
            UserStatus = UserStatusStructViewModel.From(outcome.Status),
            QuestChapter = QuestChapterStructViewModel.From(outcome.QuestChapter),
            Missions = [.. outcome.Missions.Select(MissionStructViewModel.From)],
            Reward = QuestFinishReward.Of(outcome),
            Tickets = [.. outcome.Tickets.Select(QuestEpisodeTicketStructViewModel.From)],
        };
    }
}
