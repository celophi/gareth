using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminGetNoticeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    private NoticeDataModel? _notice = Notice();

    public AdminGetNoticeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(() => _notice, ImageId);
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin get notice should return the saved notice")]
    public async Task Test1()
    {
        When("I get the notice");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminNoticePath);

        Then("I expect it as it was saved");
        await response.ShouldBeOkWithResponseAsync(
            new TestNoticeRecord
            {
                Id = NoticeId,
                Title = "Holiday notice",
                Html = "<p>Enjoy the event.</p>",
                StartsAt = Defaults.UtcNow.AddDays(-1),
                EndsAt = null,
            });
    }

    [Fact(DisplayName = "Admin get notice should leave out unsafe HTML that is already in the database")]
    public async Task Test2()
    {
        Given("a stored notice with scripts, outside images and one image of its own");
        _notice = Notice() with { Html = UnsafeHtml };

        When("I get the notice");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminNoticePath);

        Then("I expect only the safe parts");
        (await response.ReadContentAsAsync<TestNoticeRecord>()).Html.ShouldBeSafe();
    }

    [Fact(DisplayName = "Admin get notice should return not found for an unknown notice")]
    public async Task Test3()
    {
        Given("no notice with that id");
        _notice = null;

        When("I get the notice");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminNoticePath);

        Then("I expect not found");
        response.ShouldBeNotFound();
    }

    [Fact(DisplayName = "Admin get notice should require the admin API key")]
    public async Task Test4()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Get, AdminNoticePath, adminKey: "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }
}
