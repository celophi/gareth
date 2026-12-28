using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestItemViewModel> Items { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestMemoryGemViewModel> MemoryGems { get; init; }

    public required IReadOnlyList<TestEquipmentViewModel> Equipments { get; init; }

    public required IReadOnlyList<TestMultiPartyViewModel> MultiParties { get; init; }

    public required IReadOnlyList<TestPartyViewModel> Parties { get; init; }

    public required IReadOnlyList<TestPointViewModel> Points { get; init; }

    public required IReadOnlyList<TestSupportPartyViewModel> SupportParties { get; init; }

    public required IReadOnlyList<object> Costumes { get; init; }

    public required IReadOnlyList<TestWeaponViewModel> Weapons { get; init; }

    public required IReadOnlyList<TestWeaponLevelViewModel> WeaponLevels { get; init; }

    public required IReadOnlyList<TestLinkLevelViewModel> LinkLevels { get; init; }

    public required IReadOnlyList<TestQuestChapterViewModel> QuestChapters { get; init; }

    public required IReadOnlyList<TestQuestStatusViewModel> QuestStatuses { get; init; }

    public required IReadOnlyList<TestQuestEpisodeTicketViewModel> QuestEpisodeTickets { get; init; }

    public required IReadOnlyList<TestStampViewModel> Stamps { get; init; }

    public required IReadOnlyList<TestTitleViewModel> Titles { get; init; }

    public required IReadOnlyList<TestTutorialViewModel> Tutorials { get; init; }

    public required IReadOnlyList<TestExchangeViewModel> Exchanges { get; init; }

    public required IReadOnlyList<TestLotteryViewModel> Lotteries { get; init; }

    public required IReadOnlyList<TestBingoMissionSheetViewModel> BingoMissionSheets { get; init; }

    public required IReadOnlyList<TestRankingPartyViewModel> RankingParties { get; init; }

    public required IReadOnlyList<TestAbyssViewModel> Abysses { get; init; }

    public required IReadOnlyList<TestAbyssTicketViewModel> AbyssTickets { get; init; }

    public required IReadOnlyList<TestAbyssCharacterViewModel> AbyssCharacters { get; init; }

    public required IReadOnlyList<object> Tokens { get; init; }
}
