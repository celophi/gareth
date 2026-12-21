using Gareth.Api.Tests.Common;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;

namespace Gareth.Api.Tests.Unit.Domain;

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

    [Fact(DisplayName = "A roster should number a new character after its sequence")]
    public void Test1()
    {
        Given("an empty roster");
        var roster = Roster.Empty;

        When("I add a character");
        var character = roster.Add(MasterCharacterId, 3, MasterWeaponId, Defaults.UtcNow);

        Then("I expect the id after the starters, and the sequence moved on");
        character.CharacterId.Should().Be("c00000003");
        roster.Sequence.Should().Be(Roster.StarterSequence + 1);
        roster.Characters.Should().Equal(character);
    }

    [Fact(DisplayName = "A roster should level a character up as it gains exp")]
    public void Test2()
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
    public void Test3()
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
}
