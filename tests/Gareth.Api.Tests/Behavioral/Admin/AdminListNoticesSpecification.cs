using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminListNoticesSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    public AdminListNoticesSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(() => null, ImageId);
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin list notices should return every saved notice, in the order the database gives them")]
    public async Task Test1()
    {
        Given("a notice with an end, and one without");
        var endsAt = Defaults.UtcNow.AddDays(1);
        _gameDatabaseProviderMock.Setup(a => a.ListNoticesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Notice() with { Id = "bounded", EndsAtUtc = endsAt.UtcDateTime }, Notice()]);

        When("I list the notices");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminPath);

        Then("I expect both, with their times in UTC");
        var startsAt = Defaults.UtcNow.AddDays(-1);
        await response.ShouldBeOkWithResponseAsync(new List<TestNoticeRecord>
        {
            new() { Id = "bounded", Title = "Holiday notice", Html = "<p>Enjoy the event.</p>", StartsAt = startsAt, EndsAt = endsAt },
            new() { Id = NoticeId, Title = "Holiday notice", Html = "<p>Enjoy the event.</p>", StartsAt = startsAt, EndsAt = null },
        });
    }

    [Fact(DisplayName = "Admin list notices should leave out unsafe HTML that is already in the database")]
    public async Task Test2()
    {
        Given("a stored notice with scripts, outside images and one image of its own");
        _gameDatabaseProviderMock.Setup(a => a.ListNoticesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Notice() with { Html = UnsafeHtml }]);

        When("I list the notices");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminPath);

        Then("I expect only the safe parts");
        (await response.ReadContentAsAsync<List<TestNoticeRecord>>()).Should().ContainSingle().Which.Html.ShouldBeSafe();
    }

    [Fact(DisplayName = "Admin list notices should require the admin API key")]
    public async Task Test3()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminPath, adminKey: "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }
}
