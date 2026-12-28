using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestFinishResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<long> ClearQuestMissionIds { get; init; }

    public required int ClearTimeRank { get; init; }

    public required bool IsClearTimeRankUp { get; init; }

    public required bool IsFirstCleared { get; init; }

    public required int UserExp { get; init; }

    public required int CharacterExp { get; init; }

    public required int WeaponExp { get; init; }

    public required int UnitExp { get; init; }

    public required int Lucre { get; init; }

    public required IReadOnlyList<long> ClearRewardIds { get; init; }

    public required long MasterMemoryGemId { get; init; }

    public required IReadOnlyList<long> DropRewardIds { get; init; }

    public required IReadOnlyList<long> TowerClearRewardIds { get; init; }

    public required IReadOnlyList<long> AbyssClearRewardIds { get; init; }

    public required int BonusNormalEventPoint { get; init; }

    public required int BonusHardEventPoint { get; init; }

    public required int SpecialBonusNormalEventPoint { get; init; }

    public required int SpecialBonusHardEventPoint { get; init; }

    public required IReadOnlyList<TestQuestPartyCharacterViewModel> PartyCharacters { get; init; }

    public required TestQuestFinishRankingViewModel Ranking { get; init; }

    public required TestQuestFinishAbyssViewModel Abyss { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required TestQuestChapterViewModel QuestChapter { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }

    public required TestRewardViewModel Reward { get; init; }

    public required IReadOnlyList<TestQuestEpisodeTicketViewModel> Tickets { get; init; }
}
