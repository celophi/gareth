using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Characters;

public class RosterTests
{
    private const long MasterCharacterId = 600210305001;
    private const long MasterWeaponId = 3201000021;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private IReadOnlyList<int> _levelExp = [0, 10, 30];

    public RosterTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(MasterCharacterId))
            .Returns(new CharacterMasterInfo(MasterCharacterId, 3, MasterWeaponId));
        _masterDataProviderMock
            .Setup(a => a.CharacterLevelExpOf(It.IsAny<int>()))
            .Returns(() => _levelExp);
    }

    [Fact(DisplayName = "A roster should level a character up as it gains exp")]
    public void Test1()
    {
        Given("a roster with a new character");
        var roster = Roster.Empty;
        var character = roster.Add(MasterCharacterId, 3, MasterWeaponId, Defaults.UtcNow);

        When("the character gains 12 exp");
        roster.GainExp(character, 12, _masterDataProviderMock.Object);

        Then("I expect 12 exp and level 2");
        roster.Characters.Single().Should().BeEquivalentTo(new { Exp = 12, Level = 2 });
    }

    [Fact(DisplayName = "A roster should give no exp to a character without level data")]
    public void Test2()
    {
        Given("a roster with a new character, and no level data");
        var roster = Roster.Empty;
        var character = roster.Add(MasterCharacterId, 3, MasterWeaponId, Defaults.UtcNow);
        _levelExp = [];

        When("the character gains 12 exp");
        roster.GainExp(character, 12, _masterDataProviderMock.Object);

        Then("I expect the character unchanged");
        roster.Characters.Single().Should().Be(character);
    }

    [Fact(DisplayName = "A new roster should start with the hero, Honeycomb and Duffle, as the original game did")]
    public void Test3()
    {
        Given("a new roster");
        var roster = Roster.Empty;

        When("I list its characters");
        var characters = roster.All(Gender.Male, Defaults.UtcNow);

        Then("I expect the hero at 1 star, and Honeycomb and Duffle at 2 stars, all at level 1");
        characters.Select(character => (character.MasterCharacterId, character.Rarity, character.Level, character.MasterWeaponId)).Should().Equal(
            (600211101001, 1, 1, 3201000032),
            (StarterRoster.HoneycombMasterCharacterId, 2, 1, 3201000028),
            (600211103001, 2, 1, 3201000002));
    }

    [Fact(DisplayName = "A roster saved with Hawkeye should keep Hawkeye")]
    public void Test4()
    {
        Given("the roster of a player who started with Hawkeye");
        var roster = new Roster([], [], Roster.StarterSequence, [], [], StarterRoster.HawkeyeMasterCharacterId);

        When("I look at the first companion");
        var companion = roster.Of(StarterRoster.CompanionCharacterId, Gender.Male, Defaults.UtcNow);

        Then("I expect Hawkeye at 3 stars with the knife");
        companion.Should().BeEquivalentTo(new { MasterCharacterId = StarterRoster.HawkeyeMasterCharacterId, Rarity = 3, MasterWeaponId = 3201000021L });
    }
}
