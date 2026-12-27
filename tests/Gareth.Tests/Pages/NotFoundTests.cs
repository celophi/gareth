using Gareth.Components.Pages;
using Gareth.Tests.Screens;

namespace Gareth.Tests.Pages;

public class NotFoundTests : BunitContext
{
    [Fact(DisplayName = "Not found page should say there is nothing at the address and point to the navigation")]
    public void Test1()
    {
        When("I show the not found page");
        var screen = this.Show<NotFound>();

        Then("I expect a level one heading and directions to the navigation");
        screen.Headings.Should().Equal("Page not found");
        screen.Text.Should().Contain("Use the navigation");
    }
}
