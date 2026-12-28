namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestUserStatusViewModel
{
    public string Name { get; init; } = default!;

    public string Comment { get; init; } = default!;

    public int Gender { get; init; }

    public TestUserRankViewModel UserRank { get; init; } = default!;

    public TestStaminaViewModel Stamina { get; init; } = default!;

    public TestStaminaViewModel EventStamina { get; init; } = default!;

    public int PartyId { get; init; }

    public int MultiPartyId { get; init; }

    public long FavoriteMasterCharacterId { get; init; }

    public int ExtendCharacterCount { get; init; }

    public int ExtendMemoryGemCount { get; init; }

    public int ExtendEquipmentCount { get; init; }

    public long RegisteredAt { get; init; }
}
