using System.Text.Json;
using Gareth.Api.Protocol;
using Gareth.Api.Tests.TestModels.Maintenance;

namespace Gareth.Api.Tests.Behavioral.Maintenance;

public class GetMaintenanceSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GetMaintenanceSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Get maintenance should return a keystream encoded notice that maintenance is off")]
    public async Task Test1()
    {
        When("I get the maintenance notice");
        var response = await GetMaintenanceAsync("/maintenance?t=1797154200.25");

        Then("I expect the response to be ok");
        response.ShouldBeOk();

        Then("I expect the decoded notice to say that maintenance is off for every region");
        var decoded = MaintenanceCodec.Apply(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        var notice = JsonSerializer.Deserialize<TestMaintenanceViewModel>(decoded, TestJson.Options);
        notice.Should().BeEquivalentTo(new TestMaintenanceViewModel
        {
            Enabled = 0,
            Start = 0,
            End = 0,
            Region = "ALL",
            Cause = [],
            Pass = [string.Empty],
            PassVersions = [string.Empty],
            TargetPlatforms = [string.Empty],
        });
    }

    [Fact(DisplayName = "Get maintenance should answer when the patched client pads the path with slashes")]
    public async Task Test2()
    {
        When("I get the maintenance notice through a slash padded path");
        var response = await GetMaintenanceAsync(_httpClient.SlashPadded("/maintenance?t=1"));

        Then("I expect the response to be ok");
        response.ShouldBeOk();
    }

    #region Helpers

    private Task<HttpResponseMessage> GetMaintenanceAsync(string path) => _httpClient.GetAsync(path);

    #endregion
}
