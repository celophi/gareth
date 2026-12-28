using Bunit.TestDoubles;
using Gareth.Components.Layout;
using Gareth.Tests.Screens;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Layout;

public class MainLayoutTests : BunitContext
{
    private static readonly RenderFragment PageBody = builder => builder.AddMarkupContent(0, "<h1>Accounts</h1>");

    private readonly BunitAuthorizationContext _authorization;

    public MainLayoutTests() => _authorization = AddAuthorization();

    [Fact(DisplayName = "Main layout should let a keyboard user skip the navigation and land on the page")]
    public void Test1()
    {
        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect the skip link to lead to the page, past the navigation");
        var page = screen.Follow("Skip to main content");
        page.Headings.Should().Equal("Accounts");
        page.Links.Should().BeEmpty();
    }

    [Theory(DisplayName = "Main layout should point the skip link at the main landmark of the current page when the address ")]
    [InlineData("has no fragment", "accounts", "accounts#main")]
    [InlineData("already has a fragment", "accounts#top", "accounts#main")]
    [InlineData("is the home page", "", "#main")]
    public void Test2(string _, string address, string expectedHref)
    {
        Given("the browser is at the address");
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect the skip link to be first and to target main on the same page");
        screen.Links[0].Should().Be(new ScreenLink("Skip to main content", expectedHref, false));
    }

    [Fact(DisplayName = "Main layout should name the site in its header and offer the primary navigation")]
    public void Test3()
    {
        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect the site name and a labelled navigation to the dashboard pages");
        screen.Text.Should().Contain("Gareth server dashboard");
        screen.Section("Primary").Links.Select(link => (link.Name, link.Address))
            .Should().Equal(("Status", string.Empty), ("Accounts", "accounts"), ("Requests", "requests"), ("Game date", "calendar"), ("Gifts", "gifts"), ("Notices", "notices"));
    }

    [Theory(DisplayName = "Main layout should mark only the current page's link as active when the browser is at ")]
    [InlineData("the status page", "", "Status")]
    [InlineData("the accounts page", "accounts", "Accounts")]
    [InlineData("the requests page", "requests", "Requests")]
    [InlineData("the game date page", "calendar", "Game date")]
    [InlineData("the gifts page", "gifts", "Gifts")]
    [InlineData("the notices page", "notices", "Notices")]
    public void Test4(string _, string address, string expectedActiveLink)
    {
        Given("the browser is at a dashboard page");
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect only that page's link to be active");
        screen.Links.Where(link => link.IsCurrentPage).Select(link => link.Name).Should().Equal(expectedActiveLink);
    }

    [Fact(DisplayName = "Main layout should include an error alert with reload and dismiss controls for Blazor to reveal")]
    public void Test5()
    {
        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect the error alert with a reload link and a labelled dismiss button");
        screen.Alert.Should().StartWith("An unhandled error has occurred.");
        screen.Link("Reload").Address.Should().Be(".");
        screen.Buttons.Should().Contain("Dismiss error");
    }

    [Fact(DisplayName = "Main layout should offer a sign-out button when the operator has signed in")]
    public void Test6()
    {
        Given("a signed-in operator");
        _authorization.SetAuthorized("operator");

        When("I show a page in the main layout");
        var screen = ShowLayout();

        Then("I expect a sign-out button in the navigation");
        screen.Section("Primary").Buttons.Should().Equal("Sign out");
    }

    [Fact(DisplayName = "Main layout should leave out the sign-out button when nobody has signed in")]
    public void Test7()
    {
        When("I show a page in the main layout without signing in");
        var screen = ShowLayout();

        Then("I expect no sign-out button");
        screen.Buttons.Should().NotContain("Sign out");
    }

    #region Helpers

    private Screen ShowLayout() =>
        this.Show<MainLayout>(parameters => parameters.Add(layout => layout.Body, PageBody));

    #endregion
}
