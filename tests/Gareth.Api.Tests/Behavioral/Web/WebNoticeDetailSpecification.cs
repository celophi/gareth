using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Web;

public sealed class WebNoticeDetailSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    private NoticeDataModel? _notice = Notice();

    public WebNoticeDetailSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(() => _notice, ImageId);
        webApplicationFactory.Mock<TimeProvider>().Setup(a => a.GetUtcNow()).Returns(() => Defaults.UtcNow);
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Web notice detail should show or hide the notice by its schedule, ")]
    [InlineData("just before it starts", 1, 100, false)]
    [InlineData("when it starts", 0, 100, true)]
    [InlineData("just before it ends", -100, 1, true)]
    [InlineData("when it ends", -100, 0, false)]
    [InlineData("long after it starts when it has no end", -100, null, true)]
    public async Task Test1(string _, int startsInTicks, int? endsInTicks, bool isShown)
    {
        Given("a notice that starts and ends that far from now");
        _notice = Notice() with
        {
            StartsAtUtc = Defaults.UtcNow.UtcDateTime.AddTicks(startsInTicks),
            EndsAtUtc = endsInTicks is { } ticks ? Defaults.UtcNow.UtcDateTime.AddTicks(ticks) : null,
        };

        When("I open its page");
        var response = await _httpClient.GetAsync($"/web/notice/detail/{NoticeId}", TestContext.Current.CancellationToken);

        Then("I expect the notice, or the page that says there are none");
        response.ShouldBeOk();
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain(isShown ? "Enjoy the event." : NoNotices);
    }

    [Fact(DisplayName = "Web notice detail should show only safe HTML and an escaped title, and forbid scripts")]
    public async Task Test2()
    {
        Given("a stored notice with unsafe HTML and a title with a tag in it");
        _notice = Notice() with { Title = "<img src=x onerror=alert(1)>", Html = UnsafeHtml };

        When("I open its page");
        var response = await _httpClient.GetAsync($"/web/notice/detail/{NoticeId}", TestContext.Current.CancellationToken);

        Then("I expect the safe parts, and headers that forbid scripts");
        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        page.ShouldBeSafe();
        page.Should().Contain("&lt;img src=x onerror=alert(1)&gt;");
        response.Headers.GetValues("Content-Security-Policy").Single().Should().Contain("script-src 'none'");
        response.Headers.GetValues("X-Content-Type-Options").Single().Should().Be("nosniff");
    }
}
