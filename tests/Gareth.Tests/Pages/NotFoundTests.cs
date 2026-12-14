using Gareth.Components.Pages;

namespace Gareth.Tests.Pages;

public class NotFoundTests : BunitContext
{
    [Fact(DisplayName = "Not found page should say there is nothing at the address and point to the navigation")]
    public void Test1()
    {
        When("I show the not found page");
        var cut = Render<NotFound>();

        Then("I expect a level one heading and directions to the navigation");
        cut.Find("h1").TextContent.Should().Be("Page not found");
        cut.Find("p").TextContent.Should().Contain("Use the navigation above");
    }
}
