using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Repositories;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace Gareth.Api.Tests.Unit.Repositories;

public class PlayerRepositoryTests
{
    private const long Number = 7;
    private const long RegisteredAt = 1734000000;
    private const long LaterAt = 1734100000;

    private static readonly string[] NotStoredForStarters =
    [
        "PlayerDataModel.StarterCharacters[0].MasterCharacterId",
        "PlayerDataModel.StarterCharacters[0].RegisteredAt",
    ];

    private static readonly string[] OnlyReadFromOldPlayers =
    [
        "PlayerDataModel.Gifts[0].ReceivedAt",
    ];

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

    [Theory(DisplayName = "Player repository should give a player stored before lottery records existed the tutorial lottery, ")]
    [InlineData("still open when the tutorial lottery step is not done", false, 0)]
    [InlineData("already confirmed when the tutorial lottery step is done", true, 1)]
    public async Task Test2(string _, bool stepDone, int drawCount)
    {
        Given("a stored player without lotteries");
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(Number)).ReturnsAsync(new PlayerDataModel
        {
            Number = Number,
            RegisteredAt = RegisteredAt,
            CompletedTutorialIds = stepDone ? [14001000001, Player.TutorialLotteryStepId] : [14001000001],
        });
        var repository = new PlayerRepository(_databaseMock.Object);

        When("I load the player");
        var player = await repository.GetByNumberAsync(AccountNumber.From(Number));

        Then("I expect the tutorial lottery, open or confirmed");
        player!.LotteryOf(Player.TutorialLotteryId)!.DrawCount.Should().Be(drawCount);
        player.HasConfirmedTutorialLottery.Should().Be(stepDone);
    }

    [Fact(DisplayName = "Player repository should save a player stored before the gift counter without its received gifts, counting on from its last gift")]
    public async Task Test4()
    {
        Given("a stored player with a received gift and a gift still to receive, and no gift counter");
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(Number)).ReturnsAsync(new PlayerDataModel
        {
            Number = Number,
            RegisteredAt = RegisteredAt,
            Gifts =
            [
                new GiftDataModel { GiftId = "g00000001", RewardType = 2, ItemId = 1050001, ItemCount = 1, RegisteredAt = RegisteredAt, ReceivedAt = LaterAt },
                new GiftDataModel { GiftId = "g00000002", RewardType = 2, ItemId = 1050001, ItemCount = 1, RegisteredAt = RegisteredAt },
            ],
        });
        PlayerDataModel? saved = null;
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback<PlayerDataModel>(data => saved = data)
            .ReturnsAsync(PlayerSave.Saved);
        var repository = new PlayerRepository(_databaseMock.Object);

        When("I load the player and save it again");
        await repository.TryUpdateAsync((await repository.GetByNumberAsync(AccountNumber.From(Number)))!);

        Then("I expect only the gift still to receive, and the counter at its last gift");
        saved!.Gifts.Select(gift => gift.GiftId).Should().Equal("g00000002");
        saved.GiftSequence.Should().Be(2);
    }

    [Fact(DisplayName = "Player repository should refuse to save a player whose mission counts nobody settled")]
    public async Task Test5()
    {
        Given("a player who drew a lottery outside the player changes, so its mission count was never settled");
        var masterDataProvider = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
        masterDataProvider.Setup(a => a.RateGroupsOf(It.IsAny<long>())).Returns([new LotteryRateGroup(8, 10000)]);
        masterDataProvider.Setup(a => a.RewardsOf(It.IsAny<long>())).Returns([new LotteryRewardMasterInfo(1, 2, 999)]);
        var player = Player.Enroll(AccountNumber.From(Number), Defaults.RegisteredAt);
        player.DrawLottery(
            new LotteryMasterInfo(6002300101, 6001003001, 3, 1, 0, 1, 0, 0, 0, 0, 0),
            masterDataProvider.Object,
            Mock.Of<IRandomProvider>(),
            Defaults.UtcNow);
        var repository = new PlayerRepository(_databaseMock.Object);

        When("I save the player");
        var save = () => repository.TryUpdateAsync(player);

        Then("I expect it refused as a programming error, and nothing written");
        await save.Should().ThrowAsync<InvalidOperationException>().WithMessage("*mission counts nobody settled*");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Player gem spends should survive BSON storage")]
    public void Test6()
    {
        Given("a player with one gem spend");
        MongoMappings.EnsureRegistered();
        var stored = StoredPlayer();
        var document = stored.ToBsonDocument();

        When("I read the player from BSON");
        var restored = BsonSerializer.Deserialize<PlayerDataModel>(document);

        Then("I expect the spend's amount, purpose and time");
        restored.GemSpends.Should().Equal(stored.GemSpends);
    }

    [Fact(DisplayName = "Players stored before gem spend history existed should have an empty history")]
    public void Test7()
    {
        Given("a player document without the history field");
        MongoMappings.EnsureRegistered();
        var document = StoredPlayer().ToBsonDocument();
        document.Remove("gemSpends");

        When("I read the older document from BSON");
        var older = BsonSerializer.Deserialize<PlayerDataModel>(document);

        Then("I expect an empty history");
        older.GemSpends.Should().BeEmpty();
    }

    #region Helpers

    [Fact(DisplayName = "Player repository's round trip should start from a stored player with a value in every field, so a new field cannot be left out of it")]
    public void Test3()
    {
        Given("the stored player the round trip loads and saves");
        var stored = StoredPlayer();

        When("I look for fields still at their default, in it and in everything it holds");
        var unset = UnsetFieldsOf(stored, nameof(PlayerDataModel)).Except(NotStoredForStarters).Except(OnlyReadFromOldPlayers).ToList();

        Then("I expect none, so the round trip checks every field");
        string.Join(", ", unset).Should().BeEmpty("a field left at its default would round-trip even if the repository dropped it");
    }

    private static IEnumerable<string> UnsetFieldsOf(object value, string path)
    {
        foreach (var property in value.GetType().GetProperties().Where(property => property.GetIndexParameters().Length == 0))
        {
            var field = property.GetValue(value);
            var fieldPath = $"{path}.{property.Name}";
            var nested = field is System.Collections.IEnumerable items and not string ? items.Cast<object>().FirstOrDefault() : field;
            if (IsDefault(field) || nested is null)
            {
                yield return fieldPath;
            }
            else if (nested.GetType().Name.EndsWith("DataModel", StringComparison.Ordinal))
            {
                foreach (var unset in UnsetFieldsOf(nested, field == nested ? fieldPath : $"{fieldPath}[0]"))
                {
                    yield return unset;
                }
            }
        }
    }

    private static bool IsDefault(object? field) => field switch
    {
        null or false or "" => true,
        string or bool => false,
        IConvertible number => Convert.ToDecimal(number, System.Globalization.CultureInfo.InvariantCulture) == 0,
        _ => false,
    };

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
        GemSpends = [new GemSpendDataModel { Amount = 50, Purpose = "Lottery 6002000101", SpentAt = LaterAt }],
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
                StatusItems = [new BalanceDataModel { MasterId = 1120001, Quantity = 2 }],
                MasterWeaponId = 3201000001,
                StrategyIds = [3],
                IsLocked = true,
                Rarity = 3,
                LimitBreakCount = 1,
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
                        MasterEquipmentSubOptionId = 3005010101, Value = 7, ValueUpCount = 1, IsDefault = true, IsHighStatus = true,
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
                MasterItemIds = [1050002],
                MasterUserTitleId = 100001,
                MasterUserTitleIdForEfficacy = 100002,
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
        EventStamina = new StaminaDataModel
        {
            Quantity = 20, LastUpdatedAt = LaterAt, RecoveryCountByGem = 3, RecoveryCountByItem = 4, LastRecoveredAt = LaterAt,
        },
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
            },
        ],
        GiftSequence = 4,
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
        HelperUses = [new HelperUseDataModel { Friend = 2, Count = 1, LastUsedAt = LaterAt }],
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
                            SubCharacter = new RankingUnitDataModel { MasterId = 600210305002, Rarity = 4, Level = 80 },
                            SubMemoryGem = new RankingUnitDataModel { MasterId = 700000002, Rarity = 3, Level = 1 },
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
                    new PartySlotDataModel { MainCharacterId = "c00000004", SubCharacterId = "c00000001", MainScore = 12, SubScore = 7 },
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
        LinkLevels = [new LinkLevelDataModel { MasterIdentityId = 600210305000, Exp = 31, Level = 3, ReceivedLevel = 2, IsConfirmed = true }],
        WeaponLevels = [new WeaponLevelDataModel { WeaponType = 8, Exp = 140, Level = 5 }],
    };

    #endregion
}
