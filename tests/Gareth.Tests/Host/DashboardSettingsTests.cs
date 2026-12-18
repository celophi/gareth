using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Gareth.Tests.Host;

public sealed class DashboardSettingsTests
{
    [Theory(DisplayName = "Dashboard should refuse to start and name the setting when the API address ")]
    [InlineData("is empty", "")]
    [InlineData("is not a web address", "not-an-address")]
    public void Test1(string _, string baseUrl)
    {
        Given("the API address setting has a value it can't use");
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("Api:BaseUrl", baseUrl));

        When("the dashboard starts");
        var start = () => factory.CreateClient();

        Then("I expect it to stop with a message that names the setting");
        start.Should().Throw<OptionsValidationException>().WithMessage("*Api:BaseUrl*");
    }
}
