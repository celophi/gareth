using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Characters;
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
        long favoriteMasterCharacterId = 0,
        int multiPartyId = Player.StarterPartyId) =>
        new(
            name,
            comment,
            gender,
            new UserRankViewModel(0, 1),
            FullStamina,
            FullStamina,
            partyId,
            multiPartyId,
            favoriteMasterCharacterId,
            0,
            0,
            0,
            Defaults.RegisteredAtGameTime);

    public static IReadOnlyList<PartyStructViewModel> StarterParties() =>
        [.. Enumerable.Range(1, Player.PartyMaxCount).Select(StarterParty)];

    public static PartyStructViewModel StarterParty(int partyId) =>
        new(
            partyId,
            [
                new PartySlotStructViewModel(StarterRoster.AvatarCharacterId, string.Empty, 0, 0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
            ],
            [],
            0,
            0,
            0);

    public static IReadOnlyList<MultiPartyStructViewModel> StarterMultiParties() =>
        [.. Enumerable.Range(1, 5).Select(StarterMultiParty)];

    public static MultiPartyStructViewModel StarterMultiParty(int partyId) =>
        new(
            partyId,
            [
                new MultiPartySlotStructViewModel(StarterRoster.AvatarCharacterId, 0),
                new MultiPartySlotStructViewModel(string.Empty, 0),
                new MultiPartySlotStructViewModel(string.Empty, 0),
            ],
            [],
            0,
            0,
            0);

    public static SupportPartyStructViewModel StarterSupportParty() =>
        new([.. Enumerable.Range(1, 9).Select(attribute => new SupportPartySlotStructViewModel(attribute, StarterRoster.AvatarCharacterId, 0))]);

    private static StaminaViewModel FullStamina =>
        new(StarterStamina, StarterStamina, Defaults.UtcNowGameTime, 0, 0, GameTime.None);
}
