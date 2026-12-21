namespace Gareth.Api.Tests.Behavioral.Gifts;

public partial class GiftSpecification
{
    [Fact(DisplayName = "User extends should add room for five characters for 20 gems")]
    public async Task Test6()
    {
        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect one extension in the status and 80 gems left");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("userStatus").GetProperty("extendCharacterCount").GetInt32().Should().Be(1);
        body.GetProperty("gem").GetRawText().Should().Be("""{"chargeAmount":0,"freeAmount":80}""");
        _player!.ExtendCharacterCount.Should().Be(1);
        _player.Gems.Should().Be(80);
    }

    [Fact(DisplayName = "User extends should refuse to extend the character box past its largest size")]
    public async Task Test7()
    {
        Given("a box of 9 characters, the largest");
        _characterLimit = 9;

        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PossessionExtendLimitReached", "This box cannot be extended any further.", "The character box holds 9, which is the most it can hold.");
    }

    [Fact(DisplayName = "User extends should refuse a box type the game does not have")]
    public async Task Test8()
    {
        Given("a request for box type 4");
        _extendsRequest.UserExtendsType = 4;

        When("I extend it");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PossessionExtendInvalid", "This box cannot be extended.", "There is no box of type 4.");
    }

    [Fact(DisplayName = "User extends should refuse to extend without the gems")]
    public async Task Test9()
    {
        Given("a player with 19 gems");
        _player = _player! with { Gems = 19 };

        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GemsInsufficient", "The player does not have enough gems.", "Extending the character box costs 20 gems; the player has 19.");
    }
}
