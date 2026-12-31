using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountNameSpecification : IDisposable
{
    private readonly AccountEditorScenario _scenario = new();

    public void Dispose() => _scenario.Dispose();

    [Fact(DisplayName = "Admin set account name should trim the name and preserve the rest of the profile")]
    public async Task Test1()
    {
        When("I rename the player");
        var response = await _scenario.SetAsync("name", new { ExpectedName = "Quilta", Name = " Rion " });

        Then("I expect the trimmed name in the summary and the stored profile");
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account!.Name.Should().Be("Rion");
        _scenario.Player.Name.Should().Be("Rion");
        _scenario.Player.Comment.Should().Be("Keep this");
        _scenario.Player.Gems.Should().Be(50);
    }

    [Theory(DisplayName = "Admin set account name should avoid a write for ")]
    [InlineData("a stale name", "Old", "Rion", HttpStatusCode.Conflict)]
    [InlineData("an unchanged name", "Quilta", " Quilta ", HttpStatusCode.OK)]
    public async Task Test2(string _, string expected, string name, HttpStatusCode status)
    {
        When("I submit the name");
        var response = await _scenario.SetAsync("name", new { ExpectedName = expected, Name = name });

        Then("I expect the result without saving");
        response.ShouldHaveStatusCode(status);
        _scenario.DatabaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account name should reject ")]
    [InlineData("an empty name", "")]
    [InlineData("a blank name", "   ")]
    [InlineData("a control character", "R\nion")]
    [InlineData("a name longer than the game allows", "Quiltanova")]
    public async Task Test3(string _, string name)
    {
        When("I submit the invalid name");
        var response = await _scenario.SetAsync("name", new { ExpectedName = "Quilta", Name = name });

        Then("I expect a validation error without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("PlayerNameInvalid", "Enter a player name of 1 to 9 characters, without control characters.");
        _scenario.DatabaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account name should accept a name of nine characters, the game's limit, with spaces around it")]
    public async Task Test4()
    {
        When("I submit nine characters with spaces around them");
        var response = await _scenario.SetAsync("name", new { ExpectedName = "Quilta", Name = " Quiltanov " });

        Then("I expect them saved without the spaces");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _scenario.Player.Name.Should().Be("Quiltanov");
    }
}
