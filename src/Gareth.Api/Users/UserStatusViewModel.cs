using Gareth.Api.Protocol;
using Gareth.Domain.Players;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Users;

public sealed record UserStatusViewModel(
    string Name,
    string Comment,
    int Gender,
    UserRankViewModel UserRank,
    StaminaViewModel Stamina,
    StaminaViewModel EventStamina,
    int PartyId,
    int MultiPartyId,
    long FavoriteMasterCharacterId,
    int ExtendCharacterCount,
    int ExtendMemoryGemCount,
    int ExtendEquipmentCount,
    GameTime RegisteredAt)
{
    public static UserStatusViewModel From(UserStatus status) => new(
        status.Profile.Name,
        status.Profile.Comment,
        (int)status.Profile.Gender,
        new UserRankViewModel(status.Rank.Exp, status.Rank.Level),
        StaminaViewModel.From(status.Stamina),
        StaminaViewModel.From(status.EventStamina),
        status.PartyId,
        status.MultiPartyId,
        status.Profile.FavoriteMasterCharacterId,
        status.Extensions?.Characters ?? 0,
        status.Extensions?.MemoryGems ?? 0,
        status.Extensions?.Equipments ?? 0,
        GameTime.Of(status.RegisteredAt));
}
