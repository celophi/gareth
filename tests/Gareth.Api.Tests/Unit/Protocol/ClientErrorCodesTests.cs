using Gareth.Api.ErrorHandling;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Protocol;

public class ClientErrorCodesTests
{
    [Theory(DisplayName = "Client error codes should give ")]
    [InlineData("the nearest client code to a refusal the client has one for", GameErrorType.GemsInsufficient, ClientErrorCodes.GemIsNotEnough)]
    [InlineData("the client's generic code to a refusal it has none for", GameErrorType.CharacterLocked, ClientErrorCodes.Common)]
    [InlineData("the original server's busy code when another request changed the player first", GameErrorType.PlayerChangedConcurrently, ClientErrorCodes.ApiLock)]
    [InlineData("the client's title screen code when the game's date has changed", GameErrorType.GameDateChanged, ClientErrorCodes.TitleBack)]
    [InlineData("the code the original server gave for a weapon the ally cannot use", GameErrorType.CharacterWeaponInvalid, ClientErrorCodes.WeaponCanNotEquip)]
    [InlineData("the code the original server gave for a quest with no tries left", GameErrorType.EpisodeNoTriesLeft, ClientErrorCodes.ItemIsNotEnough)]
    public void Test1(string _, GameErrorType errorType, int expected)
    {
        When("I look up the code");
        var code = ClientErrorCodes.CodeOf(errorType);

        Then("I expect that code");
        code.Should().Be(expected);
    }

    [Theory(DisplayName = "Client error codes should give no code to a request that is not a valid game request, which stays a bad request: ")]
    [InlineData(GameErrorType.SignatureInvalid)]
    [InlineData(GameErrorType.RequestExpired)]
    [InlineData(GameErrorType.AccountNotFound)]
    public void Test2(GameErrorType errorType)
    {
        When("I look up the code");
        var code = ClientErrorCodes.CodeOf(errorType);

        Then("I expect none");
        code.Should().BeNull();
    }
}
