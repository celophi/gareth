using Gareth.Domain.Characters;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Characters;

public partial class CharacterSetsSpecification
{
    [Fact(DisplayName = "User gets should send the kept weapons, the worn ones and the lock")]
    public async Task Test4()
    {
        Given("the avatar locked with the custom lance");
        _player = _player with
        {
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.AvatarCharacterId, Level = 1, MasterWeaponId = CustomLanceId, IsLocked = true }],
        };

        When("I get the user");
        var response = await _httpClient.PostGameAsync("/api/user/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the custom lance worn, every weapon owned once and the lock");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var avatar = body.GetProperty("characters").EnumerateArray().Single(character =>
            character.GetProperty("characterId").GetString() == StarterRoster.AvatarCharacterId);
        avatar.GetProperty("masterWeaponId").GetInt64().Should().Be(CustomLanceId);
        avatar.GetProperty("isLocked").GetBoolean().Should().BeTrue();
        body.GetProperty("weapons").EnumerateArray().Select(weapon => weapon.GetProperty("masterWeaponId").GetInt64())
            .Should().BeEquivalentTo([CustomLanceId, CompanionKnifeId, DuffleLanceId, DuffleOnlyLanceId, CustomKnifeId]);
        body.GetProperty("weaponLevels").EnumerateArray().Select(level => level.GetProperty("weaponType").GetInt32())
            .Should().BeEquivalentTo([LanceWeaponType, KnifeWeaponType]);
    }
}
