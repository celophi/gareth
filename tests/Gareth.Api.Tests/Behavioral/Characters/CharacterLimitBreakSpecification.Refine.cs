using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Characters;

public partial class CharacterLimitBreakSpecification
{
    [Theory(DisplayName = "Character refine should cap a star three character's level at 50 plus 4 per limit break when ")]
    [InlineData("it has no limit breaks", 0, 50, 490)]
    [InlineData("it has one limit break", 1, 54, 530)]
    public async Task Test8(string _, int limitBreakCount, int level, int exp)
    {
        Given("the star three character at level 50 with that many limit breaks");
        _player = _player with
        {
            Characters = [.. _player.Characters.Select(c => c.CharacterId == "c00000003" ? c with { Exp = 490, LimitBreakCount = limitBreakCount } : c)],
        };

        When("I use 1,000 exp of tomes on it");
        var response = await _httpClient.PostGameAsync(
            "/api/character/refine",
            new TestCharacterRefineRequestViewModel { CharacterId = "c00000003", Items = [new(SmallTomeId, 10)], StatusItems = [], Hdr = Defaults.Hdr },
            Defaults.PlayerId);

        Then("I expect it to stop at the cap");
        response.ShouldBeOk();
        _player.Characters.Single(character => character.CharacterId == "c00000003")
            .Should().Match<CharacterDataModel>(character => character.Level == level && character.Exp == exp);
    }
}
