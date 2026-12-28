using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Repositories;

namespace Gareth.Infrastructure.Tests.Repositories;

public class PlayerRepositoryTests
{
    private const long Number = StoredPlayers.Number;
    private const long RegisteredAt = StoredPlayers.RegisteredAt;
    private const long LaterAt = StoredPlayers.LaterAt;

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
        var stored = StoredPlayers.WithEveryField();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(Number)).ReturnsAsync(stored);
        PlayerDataModel? saved = null;
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback<PlayerDataModel>(data => saved = data)
            .ReturnsAsync(DocumentSave.Saved);
        var repository = new PlayerRepository(_databaseMock.Object);

        Given("the player loaded");
        var player = await repository.GetByNumberAsync(AccountNumber.From(Number));

        When("I save it again");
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
            .ReturnsAsync(DocumentSave.Saved);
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

    #region Helpers

    [Fact(DisplayName = "Player repository's round trip should start from a stored player with a value in every field, so a new field cannot be left out of it")]
    public void Test3()
    {
        Given("the stored player the round trip loads and saves");
        var stored = StoredPlayers.WithEveryField();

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

    #endregion
}
