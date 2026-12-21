using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Repositories;

namespace Gareth.Api.Tests.Unit.Repositories;

public class PlayerRepositoryTests
{
    private const long Number = 7;
    private const long RegisteredAt = 1734000000;
    private const long LaterAt = 1734100000;

    private readonly Mock<IGameDatabaseProvider> _databaseMock = new();

    [Fact(DisplayName = "Player repository should save every stored field unchanged when a player is loaded and saved again")]
    public async Task Test1()
    {
        Given("a stored player with a value in every field");
        var stored = StoredPlayer();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(Number)).ReturnsAsync(stored);
        PlayerDataModel? saved = null;
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback<PlayerDataModel>(data => saved = data)
            .ReturnsAsync(PlayerSave.Saved);
        var repository = new PlayerRepository(_databaseMock.Object);

        When("I load the player and save it again");
        var player = await repository.GetByNumberAsync(AccountNumber.From(Number));
        var isSaved = await repository.TryUpdateAsync(player!);

        Then("I expect the same stored player");
        isSaved.Should().BeTrue();
        saved.Should().BeEquivalentTo(stored, options => options.WithStrictOrdering());
    }

    #region Helpers

    private static PlayerDataModel StoredPlayer() => new()
    {
        Number = Number,
        Name = "Rina",
        Comment = "Hello",
        Gender = 2,
        FavoriteMasterCharacterId = 600210305001,
        TitleIds = [100000001],
        CompletedTutorialIds = [14001000001, 14001000002],
        Region = "us",
        RankExp = 120,
        RankLevel = 3,
        RegisteredAt = RegisteredAt,
        Version = 5,
        Gems = 300,
        Items = [new BalanceDataModel { MasterId = 1050001, Quantity = 4 }],
        Points = [new BalanceDataModel { MasterId = 401010001, Quantity = 900 }],
        Characters =
        [
            new CharacterDataModel
            {
                CharacterId = "c00000004",
                MasterCharacterId = 600210305001,
                Rarity = 4,
                Level = 12,
                Exp = 340,
                MasterWeaponId = 3201000052,
                RegisteredAt = LaterAt,
                StatusItems = [new BalanceDataModel { MasterId = 1120001, Quantity = 2 }],
                StrategyIds = [1, 2],
                IsLocked = true,
                LimitBreakCount = 1,
            },
        ],
        CharacterSequence = 4,
        StarterCharacters =
        [
            new CharacterDataModel
            {
                CharacterId = "c00000001",
                Level = 5,
                Exp = 80,
                StatusItems = [],
                MasterWeaponId = 3201000001,
                StrategyIds = [3],
                IsLocked = false,
                Rarity = 3,
                LimitBreakCount = 0,
            },
        ],
        Weapons = [new WeaponDataModel { MasterWeaponId = 3201000052, RegisteredAt = LaterAt }],
        ManaBoards = [new ManaBoardDataModel { CharacterId = "c00000004", UnlockedPanelIds = [11, 12] }],
        Equipments =
        [
            new EquipmentDataModel
            {
                EquipmentId = "e00000001",
                MasterEquipmentId = 3001001101,
                Rarity = 2,
                Level = 4,
                Exp = 360,
                MasterEquipmentMainOptionId = 3004010101,
                SubOptions =
                [
                    new EquipmentSubOptionDataModel
                    {
                        MasterEquipmentSubOptionId = 3005010101, Value = 7, ValueUpCount = 1, IsDefault = true, IsHighStatus = false,
                    },
                ],
                CharacterId = "c00000004",
                IsLocked = true,
                RegisteredAt = LaterAt,
            },
        ],
        EquipmentSequence = 1,
        Parties =
        [
            new PartyDataModel
            {
                PartyId = 1,
                Slots = [new PartySlotDataModel { MainCharacterId = "c00000001", SubCharacterId = "c00000004", MainScore = 10, SubScore = 20 }],
                MasterItemIds = [1010001],
                MasterUserTitleId = 100000001,
                MasterUserTitleIdForEfficacy = 100000002,
                Score = 30,
            },
        ],
        SelectedPartyId = 1,
        MultiParties =
        [
            new MultiPartyDataModel
            {
                PartyId = 2,
                Slots = [new MultiPartySlotDataModel { CharacterId = "c00000004", Score = 5 }],
                MasterItemIds = [],
                MasterUserTitleId = 0,
                MasterUserTitleIdForEfficacy = 0,
                Score = 5,
            },
        ],
        SelectedMultiPartyId = 2,
        SupportSlots = [new SupportPartySlotDataModel { Attribute = 4, CharacterId = "c00000004", Score = 6 }],
        QuestChapters =
        [
            new QuestChapterDataModel
            {
                MasterQuestChapterId = 210010001101,
                PlayCount = 3,
                ClearCount = 2,
                ClearTime = 95,
                TreasureChestIds = [271000000001],
                ClearedMissionIds = [1],
            },
        ],
        QuestBattle = new QuestBattleDataModel
        {
            MasterQuestChapterId = 210010001102,
            Enemies = [new QuestEnemyDropsDataModel { EnemyId = 5, MasterQuestDropIds = [271021001101] }],
            ContinueCount = 1,
        },
        LastPaidQuestDrops = new PaidQuestDropsDataModel { MasterQuestChapterId = 210010001101, MasterQuestDropIds = [271021001102] },
        Stamina = new StaminaDataModel
        {
            Quantity = 18, LastUpdatedAt = LaterAt, RecoveryCountByGem = 1, RecoveryCountByItem = 2, LastRecoveredAt = LaterAt,
        },
        EventStamina = new StaminaDataModel { Quantity = 20, LastUpdatedAt = LaterAt },
        Gifts =
        [
            new GiftDataModel
            {
                GiftId = "g00000001",
                RewardType = 2,
                ItemId = 1050001,
                ItemCount = 3,
                MasterReasonId = 1,
                RegisteredAt = RegisteredAt,
                ReceivedAt = LaterAt,
            },
        ],
        ExtendCharacterCount = 5,
        ExtendMemoryGemCount = 6,
        ExtendEquipmentCount = 7,
        Lotteries =
        [
            new LotteryDataModel
            {
                MasterLotteryId = 6002000101,
                DrawCount = 2,
                DailyDrawCount = 1,
                LastDrawAt = LaterAt,
                RegisteredAt = RegisteredAt,
                Step = 2,
                Point = 20,
            },
        ],
        Exchanges = [new ExchangeDataModel { MasterExchangeItemId = 6001003001, Count = 2, CountedAt = LaterAt }],
        LoginBonuses =
        [
            new LoginBonusDataModel { MasterLoginBonusId = 51000020001, LastReceivedLap = 1, LastReceivedDay = 3, LastReceivedAt = LaterAt },
        ],
        MemoryGems =
        [
            new MemoryGemDataModel
            {
                MemoryGemId = "m00000001",
                MasterMemoryGemId = 700000001,
                Exp = 50,
                Level = 2,
                LimitBreakCount = 1,
                CharacterId = "c00000004",
                IsLocked = true,
                RegisteredAt = LaterAt,
            },
        ],
        MemoryGemSequence = 1,
        Missions = [new MissionDataModel { MasterMissionId = 8001013302, Count = 5, Status = 1 }],
        BingoSheets = [new BingoSheetDataModel { MasterBingoMissionSheetId = 8100000001, LineCount = 1 }],
        MissionsSeenAt = LaterAt,
        Abysses =
        [
            new AbyssDataModel
            {
                MasterAbyssId = 900100000002,
                IsChallenging = true,
                IsSectionStarted = true,
                ClearedSectionQuestNumber = 1,
                BossDamage = 150,
                QuestStage = 3,
                MaxMasterQuestChapterId = 210041010110,
                CursorMasterQuestChapterId = 210041010110,
                CheckpointMasterQuestChapterId = 210041010110,
                StartedAt = LaterAt,
                ChallengeCount = 1,
                RecoveryChallengeCount = 1,
                DailyRecoveryChallengeCount = 1,
                LastChallengedAt = LaterAt,
                LastRecoveredAt = LaterAt,
                Characters = [new AbyssCharacterDataModel { CharacterId = "c00000004", MasterCharacterId = 600210305001, UseCount = 2 }],
            },
        ],
        EpisodeTickets =
        [
            new EpisodeTicketDataModel { MasterQuestEpisodeId = 200000031003, ConsumedCount = 2, LastConsumedAt = LaterAt },
            new EpisodeTicketDataModel { MasterQuestEpisodeId = 200000031004 },
        ],
        Rankings =
        [
            new RankingDataModel
            {
                MasterEventId = 320000001001,
                Best = new RankingRunDataModel
                {
                    MasterQuestEpisodeId = 200000032001,
                    MasterQuestChapterId = 210032001101,
                    TotalScore = 23214,
                    ScorePoint = 18000,
                    ClearBonusPoint = 2000,
                    TimeBonusPoint = 3214,
                    EnemyTotalDamage = 90000,
                    CharacterTotalDamage = 1200,
                    ClearTime = 95,
                    Party =
                    [
                        new RankingSlotDataModel
                        {
                            MainCharacter = new RankingUnitDataModel { MasterId = 600210305001, Rarity = 5, Level = 100 },
                            MainMemoryGem = new RankingUnitDataModel { MasterId = 700000001, Rarity = 4, Level = 2 },
                        },
                    ],
                    AchievedAt = LaterAt,
                },
                ReportedUserIds = [1000002],
                LastReportedAt = LaterAt,
                IsRewarded = true,
            },
            new RankingDataModel { MasterEventId = 320000002001 },
        ],
        RankingParties =
        [
            new RankingPartyDataModel
            {
                MasterQuestEpisodeId = 200000032001,
                PartyId = 2,
                Slots =
                [
                    new PartySlotDataModel { MainCharacterId = "c00000004", MainScore = 12 },
                    new PartySlotDataModel(),
                    new PartySlotDataModel(),
                ],
                MasterItemIds = [1050001],
                MasterUserTitleId = 100000001,
                MasterUserTitleIdForEfficacy = 100000001,
                IsSelected = true,
                Score = 12,
            },
        ],
    };

    #endregion
}
