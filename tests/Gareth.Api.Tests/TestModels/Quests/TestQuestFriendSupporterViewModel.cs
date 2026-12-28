using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestFriendSupporterViewModel
{
    public required long UserId { get; init; }

    public required int Attribute { get; init; }

    public required int SupportCount { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestMemoryGemViewModel> MemoryGems { get; init; }

    public required IReadOnlyList<TestEquipmentViewModel> Equipments { get; init; }

    public required long Score { get; init; }
}
