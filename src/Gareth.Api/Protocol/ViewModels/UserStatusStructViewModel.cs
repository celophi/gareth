using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record UserStatusStructViewModel(
    string Name,
    string Comment,
    int Gender,
    UserRankStructViewModel UserRank,
    StaminaStructViewModel Stamina,
    StaminaStructViewModel EventStamina,
    int PartyId,
    int MultiPartyId,
    long FavoriteMasterCharacterId,
    int ExtendCharacterCount,
    int ExtendMemoryGemCount,
    int ExtendEquipmentCount,
    GameTime RegisteredAt)
{
    public static UserStatusStructViewModel From(UserStatus status) => new(
        status.Profile.Name,
        status.Profile.Comment,
        (int)status.Profile.Gender,
        new UserRankStructViewModel(status.Rank.Exp, status.Rank.Level),
        StaminaStructViewModel.From(status.Stamina),
        StaminaStructViewModel.From(status.EventStamina),
        status.PartyId,
        status.MultiPartyId,
        status.Profile.FavoriteMasterCharacterId,
        status.Extensions?.Characters ?? 0,
        status.Extensions?.MemoryGems ?? 0,
        status.Extensions?.Equipments ?? 0,
        GameTime.Of(status.RegisteredAt));
}
