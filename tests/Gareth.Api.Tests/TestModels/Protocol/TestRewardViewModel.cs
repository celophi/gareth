namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRewardViewModel
{
    public required IReadOnlyList<TestItemViewModel> Items { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestLinkLevelViewModel> LinkLevels { get; init; }

    public required IReadOnlyList<TestMemoryGemViewModel> MemoryGems { get; init; }

    public required IReadOnlyList<TestEquipmentViewModel> Equipments { get; init; }

    public required IReadOnlyList<TestWeaponViewModel> Weapons { get; init; }

    public required IReadOnlyList<TestWeaponLevelViewModel> WeaponLevels { get; init; }

    public required IReadOnlyList<object> Costumes { get; init; }

    public required IReadOnlyList<TestPointViewModel> Points { get; init; }

    public required IReadOnlyList<TestStampViewModel> Stamps { get; init; }

    public required IReadOnlyList<TestTitleViewModel> Titles { get; init; }

    public required IReadOnlyList<TestGiftViewModel> Gifts { get; init; }

    public required IReadOnlyList<TestLotteryEquipmentRewardViewModel> LotteryEquipmentRewards { get; init; }

    public required IReadOnlyList<TestGemViewModel> Gems { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }

    public required IReadOnlyList<object> UserStatuses { get; init; }
}
