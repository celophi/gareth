using Gareth.Infrastructure.Providers.Database;

using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Web;

public sealed class WebAnnouncementsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    public WebAnnouncementsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        webApplicationFactory.Mock<TimeProvider>().Setup(a => a.GetUtcNow()).Returns(() => Defaults.UtcNow);
        _gameDatabaseProviderMock.SetUpActiveNotices();
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Web announcements should show the notices active now, with safe HTML and an escaped title")]
    public async Task Test1()
    {
        Given("two active notices, one with unsafe HTML and a title with a tag in it");
        _gameDatabaseProviderMock.SetUpActiveNotices(
            Notice() with { Title = "<img src=x onerror=alert(1)>", Html = UnsafeHtml },
            Notice() with { Id = "second", Title = "Second notice" });

        When("I open the page");
        var response = await _httpClient.GetAsync("/web/announcement", TestContext.Current.CancellationToken);

        Then("I expect both notices, linked to their own pages");
        response.ShouldBeOk();
        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        page.ShouldBeSafe();
        page.Should().Contain("&lt;img src=x onerror=alert(1)&gt;").And.Contain("Second notice").And.Contain("/web/notice/detail/second");
        page.Should().NotContain(NoNotices);
    }

    [Fact(DisplayName = "Web announcements should say there are none when no notice is active")]
    public async Task Test2()
    {
        When("I open the page with no active notices");
        var response = await _httpClient.GetAsync("/web/announcement", TestContext.Current.CancellationToken);

        Then("I expect the page that says so");
        response.ShouldBeOk();
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(NoNotices);
    }
}
