using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Characters;

public class LinkLevelBookTests
{
    private const long Hawkeye = 600100011201;
    private const long Duffle = 600100011103;
    private const long Unlisted = 600100019999;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public LinkLevelBookTests()
    {
        foreach (var identityId in new[] { Hawkeye, Duffle })
        {
            _masterDataProviderMock
                .Setup(a => a.LinkLevelsOf(identityId))
                .Returns([new(identityId, 1, 0, 101), new(identityId, 2, 2, 102), new(identityId, 3, 5, 103)]);
        }
    }

    [Fact(DisplayName = "Link level book should add the exp once for each identity, raise the level and stop at the last level's exp")]
    public void Test1()
    {
        Given("a book where Duffle is one exp short of the last level");
        var book = new LinkLevelBook([new LinkLevel(Duffle, 4, 2, 2, true)]);

        When("Hawkeye twice, Duffle and an identity without link levels gain 3 exp");
        var gained = book.Gain([Hawkeye, Hawkeye, Duffle, Unlisted], 3, _masterDataProviderMock.Object);

        Then("I expect Hawkeye at level 2 with 3 exp, Duffle at the last level's 5 exp, and nothing for the other");
        gained.Should().Equal(new LinkLevel(Hawkeye, 3, 2, 0, false), new LinkLevel(Duffle, 5, 3, 2, true));
        book.Stored.Should().Equal(new LinkLevel(Duffle, 5, 3, 2, true), new LinkLevel(Hawkeye, 3, 2, 0, false));
    }

    [Fact(DisplayName = "Link level book should list an owned identity with link levels as new at level 1, after the stored ones in id order")]
    public void Test2()
    {
        Given("a book with Hawkeye stored");
        var book = new LinkLevelBook([new LinkLevel(Hawkeye, 3, 2, 1, true)]);

        When("I list it for a player who owns Duffle, Hawkeye and an identity without link levels");
        var all = book.All([Hawkeye, Unlisted, Duffle], _masterDataProviderMock.Object);

        Then("I expect Duffle fresh and Hawkeye as stored");
        all.Should().Equal(LinkLevel.Fresh(Duffle), new LinkLevel(Hawkeye, 3, 2, 1, true));
        LinkLevel.Fresh(Duffle).Should().Be(new LinkLevel(Duffle, 0, 1, 0, false));
    }

    [Fact(DisplayName = "Link level book should claim the reward of every level reached since the last claim")]
    public void Test3()
    {
        Given("Hawkeye at level 3 with level 1 claimed, and Duffle with nothing to claim");
        var book = new LinkLevelBook([new LinkLevel(Hawkeye, 5, 3, 1, false), new LinkLevel(Duffle, 2, 2, 2, false)]);

        When("I claim both");
        var first = book.Receive([Hawkeye, Duffle], _masterDataProviderMock.Object);

        Then("I expect the rewards of levels 2 and 3, and Hawkeye's claim moved to level 3");
        first.MasterRewardGroupIds.Should().Equal(102, 103);
        first.LinkLevels.Should().Equal(new LinkLevel(Hawkeye, 5, 3, 3, false));
    }

    [Fact(DisplayName = "Link level book should claim nothing again when every reached level is already claimed")]
    public void Test4()
    {
        Given("Hawkeye at level 3 with level 1 claimed, and Duffle with nothing to claim, both claimed once");
        var book = new LinkLevelBook([new LinkLevel(Hawkeye, 5, 3, 1, false), new LinkLevel(Duffle, 2, 2, 2, false)]);
        book.Receive([Hawkeye, Duffle], _masterDataProviderMock.Object);

        When("I claim both again");
        var second = book.Receive([Hawkeye, Duffle], _masterDataProviderMock.Object);

        Then("I expect no rewards and no claims moved");
        second.MasterRewardGroupIds.Should().BeEmpty();
        second.LinkLevels.Should().BeEmpty();
    }

    [Fact(DisplayName = "Link level book should mark the identities the game confirmed as seen, adding an entry for a new one")]
    public void Test5()
    {
        Given("a book with Hawkeye not yet seen");
        var book = new LinkLevelBook([new LinkLevel(Hawkeye, 3, 2, 0, false)]);

        When("the game confirms Hawkeye and Duffle");
        var confirmed = book.Confirm([Hawkeye, Duffle, Hawkeye]);

        Then("I expect both confirmed and kept");
        confirmed.Should().Equal(new LinkLevel(Hawkeye, 3, 2, 0, true), new LinkLevel(Duffle, 0, 1, 0, true));
        book.Stored.Should().HaveCount(2);
    }
}
