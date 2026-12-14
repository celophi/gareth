using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Tests.Common;

public static class ExpectedViewModels
{
    public const int StarterStamina = 50;

    public static UserStatusViewModel StarterUserStatus(
        string name = "",
        string comment = "",
        int gender = 0,
        int partyId = Player.StarterPartyId,
        long favoriteMasterCharacterId = 0) =>
        new(
            name,
            comment,
            gender,
            new UserRankViewModel(0, 1),
            FullStamina,
            FullStamina,
            partyId,
            Player.StarterPartyId,
            favoriteMasterCharacterId,
            0,
            0,
            0,
            Defaults.RegisteredAtUnixSeconds);

    public static IReadOnlyList<PartyStructViewModel> StarterParties() =>
        [.. Enumerable.Range(1, Player.PartyMaxCount).Select(StarterParty)];

    public static PartyStructViewModel StarterParty(int partyId) =>
        new(
            partyId,
            [
                new PartySlotStructViewModel(StarterRoster.AvatarCharacterId, string.Empty, 0, 0),
                new PartySlotStructViewModel(
                    partyId == Player.StarterPartyId ? StarterRoster.CompanionCharacterId : string.Empty,
                    string.Empty,
                    0,
                    0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
            ],
            [],
            0,
            0,
            0);

    private static StaminaViewModel FullStamina =>
        new(StarterStamina, StarterStamina, Defaults.UtcNowUnixSeconds, 0, 0, 0);
}
