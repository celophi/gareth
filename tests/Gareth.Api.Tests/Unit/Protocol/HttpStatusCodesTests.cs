using Gareth.Api.ErrorHandling;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Protocol;

public class HttpStatusCodesTests
{
    [Theory(DisplayName = "Http status codes should give ")]
    [InlineData("not found when there is no such notice", GameErrorType.NoticeNotFound, 404)]
    [InlineData("not found when no notice shows the image", GameErrorType.NoticeImageNotFound, 404)]
    [InlineData("not found when there is no such game file", GameErrorType.AssetNotFound, 404)]
    [InlineData("not found when there is no such player", GameErrorType.PlayerNotFound, 404)]
    [InlineData("not found when there are no such trader points", GameErrorType.TraderPointItemNotFound, 404)]
    [InlineData("not found when there is no such inventory item", GameErrorType.InventoryItemNotFound, 404)]
    [InlineData("conflict when a balance changed after it was shown", GameErrorType.AccountBalanceChanged, 409)]
    [InlineData("bad request to a balance that is out of range", GameErrorType.AccountBalanceInvalid, 400)]
    [InlineData("bad request to a notice that breaks a rule", GameErrorType.NoticeInvalid, 400)]
    public void Test1(string _, GameErrorType errorType, int expected)
    {
        When("I look up the status");
        var status = HttpStatusCodes.StatusOf(errorType);

        Then("I expect that status");
        status.Should().Be(expected);
    }
}
