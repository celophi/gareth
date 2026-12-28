using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Api.Tests.Common;

public static class ExpectedViewModels
{
    public const int StarterStamina = 50;

    public static TestRewardViewModel NoReward => new()
    {
        Items = [],
        Characters = [],
        LinkLevels = [],
        MemoryGems = [],
        Equipments = [],
        Weapons = [],
        WeaponLevels = [],
        Costumes = [],
        Points = [],
        Stamps = [],
        Titles = [],
        Gifts = [],
        LotteryEquipmentRewards = [],
        Gems = [],
        Missions = [],
        UserStatuses = [],
    };

    public static TestUserStatusViewModel StarterUserStatus(
        string name = "",
        string comment = "",
        int gender = 0,
        int partyId = Player.StarterPartyId,
        long favoriteMasterCharacterId = 0,
        int multiPartyId = Player.StarterPartyId) =>
        new()
        {
            Name = name,
            Comment = comment,
            Gender = gender,
            UserRank = new TestUserRankViewModel { Exp = 0, Level = 1 },
            Stamina = FullStamina,
            EventStamina = FullStamina,
            PartyId = partyId,
            MultiPartyId = multiPartyId,
            FavoriteMasterCharacterId = favoriteMasterCharacterId,
            ExtendCharacterCount = 0,
            ExtendMemoryGemCount = 0,
            ExtendEquipmentCount = 0,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        };

    public static IReadOnlyList<TestPartyViewModel> StarterParties() =>
        [.. Enumerable.Range(1, Player.PartyMaxCount).Select(StarterParty)];

    public static TestPartyViewModel StarterParty(int partyId) =>
        new()
        {
            PartyId = partyId,
            Slots =
            [
                new TestPartySlotViewModel
                {
                    MainCharacterId = StarterRoster.AvatarCharacterId,
                    SubCharacterId = string.Empty,
                    MainScore = 0,
                    SubScore = 0,
                },
                new TestPartySlotViewModel { MainCharacterId = string.Empty, SubCharacterId = string.Empty, MainScore = 0, SubScore = 0 },
                new TestPartySlotViewModel { MainCharacterId = string.Empty, SubCharacterId = string.Empty, MainScore = 0, SubScore = 0 },
            ],
            MasterItemIds = [],
            MasterUserTitleId = 0,
            MasterUserTitleIdForEfficacy = 0,
            Score = 0,
        };

    public static IReadOnlyList<TestMultiPartyViewModel> StarterMultiParties() =>
        [.. Enumerable.Range(1, 5).Select(StarterMultiParty)];

    public static TestMultiPartyViewModel StarterMultiParty(int partyId) =>
        new()
        {
            PartyId = partyId,
            Slots =
            [
                new TestMultiPartySlotViewModel { CharacterId = StarterRoster.AvatarCharacterId, Score = 0 },
                new TestMultiPartySlotViewModel { CharacterId = string.Empty, Score = 0 },
                new TestMultiPartySlotViewModel { CharacterId = string.Empty, Score = 0 },
            ],
            MasterItemIds = [],
            MasterUserTitleId = 0,
            MasterUserTitleIdForEfficacy = 0,
            Score = 0,
        };

    public static TestSupportPartyViewModel StarterSupportParty() =>
        new()
        {
            Slots =
            [
                .. Enumerable.Range(1, 9).Select(attribute => new TestSupportPartySlotViewModel { Attribute = attribute, CharacterId = StarterRoster.AvatarCharacterId, Score = 0 }),
            ],
        };

    private static TestStaminaViewModel FullStamina =>
        new()
        {
            Quantity = StarterStamina,
            MaxQuantity = StarterStamina,
            LastUpdatedTime = Defaults.UtcNowUnixSeconds,
            RecoveryCountByGem = 0,
            RecoveryCountByItem = 0,
            LastStaminaRecoveredAt = 0,
        };
}
