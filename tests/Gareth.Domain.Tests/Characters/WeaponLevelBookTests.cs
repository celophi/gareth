using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Characters;

public class WeaponLevelBookTests
{
    private const int Knife = 4;
    private const int Lance = 8;
    private const int Unlisted = 99;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public WeaponLevelBookTests()
    {
        foreach (var weaponType in new[] { Knife, Lance })
        {
            _masterDataProviderMock
                .Setup(a => a.WeaponLevelsOf(weaponType))
                .Returns([new(weaponType, 1, 0), new(weaponType, 2, 2), new(weaponType, 3, 6)]);
        }
    }

    [Fact(DisplayName = "Weapon level book should add the exp for each character of a weapon type, raise the level and stop at the last level's exp")]
    public void Test1()
    {
        Given("a book with the knife one exp short of the last level");
        var book = new WeaponLevelBook([new WeaponLevel(Knife, 5, 2)]);

        When("two lances, a knife and a weapon type without levels gain 2 exp each");
        var gained = book.Gain([Lance, Knife, Lance, Unlisted], 2, _masterDataProviderMock.Object);

        Then("I expect the knife at the last level's 6 exp, and the lance at level 2 with 4 exp");
        gained.Should().Equal(new WeaponLevel(Knife, 6, 3), new WeaponLevel(Lance, 4, 2));
        book.Stored.Should().Equal(new WeaponLevel(Knife, 6, 3), new WeaponLevel(Lance, 4, 2));
    }

    [Fact(DisplayName = "Weapon level book should list each weapon type at level 1 until it gains exp, in type order")]
    public void Test2()
    {
        Given("a book with the lance stored");
        var book = new WeaponLevelBook([new WeaponLevel(Lance, 4, 2)]);

        When("I list it with the knife and lance types");
        var all = book.All([Lance, Knife]);

        Then("I expect the knife fresh and the lance as stored");
        all.Should().Equal(new WeaponLevel(Knife, 0, 1), new WeaponLevel(Lance, 4, 2));
    }

    [Fact(DisplayName = "Weapon level book should change nothing when there is no exp to add")]
    public void Test3()
    {
        Given("an empty book");
        var book = WeaponLevelBook.Empty;

        When("the lance gains no exp");
        var gained = book.Gain([Lance], 0, _masterDataProviderMock.Object);

        Then("I expect nothing gained or stored");
        gained.Should().BeEmpty();
        book.Stored.Should().BeEmpty();
    }
}
