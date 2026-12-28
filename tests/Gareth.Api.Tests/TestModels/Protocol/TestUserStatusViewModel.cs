namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestUserStatusViewModel
{
    public required string Name { get; init; }

    public required string Comment { get; init; }

    public required int Gender { get; init; }

    public required TestUserRankViewModel UserRank { get; init; }

    public required TestStaminaViewModel Stamina { get; init; }

    public required TestStaminaViewModel EventStamina { get; init; }

    public required int PartyId { get; init; }

    public required int MultiPartyId { get; init; }

    public required long FavoriteMasterCharacterId { get; init; }

    public required int ExtendCharacterCount { get; init; }

    public required int ExtendMemoryGemCount { get; init; }

    public required int ExtendEquipmentCount { get; init; }

    public required long RegisteredAt { get; init; }
}
