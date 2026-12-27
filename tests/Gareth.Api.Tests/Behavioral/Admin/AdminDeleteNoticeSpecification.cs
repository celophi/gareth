using System.Net;
using Gareth.Infrastructure.Providers.Database;

using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminDeleteNoticeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    public AdminDeleteNoticeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Admin delete notice should return ")]
    [InlineData("no content for a saved notice", true, HttpStatusCode.NoContent)]
    [InlineData("not found for an unknown notice", false, HttpStatusCode.NotFound)]
    public async Task Test1(string _, bool isDeleted, HttpStatusCode expected)
    {
        Given("a database that does or doesn't have the notice");
        _gameDatabaseProviderMock.Setup(a => a.DeleteNoticeAsync(NoticeId, It.IsAny<CancellationToken>())).ReturnsAsync(isDeleted);

        When("I delete the notice");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Delete, AdminNoticePath);

        Then("I expect that answer, and the database asked once");
        response.ShouldHaveStatusCode(expected);
        _gameDatabaseProviderMock.Verify(a => a.DeleteNoticeAsync(NoticeId, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact(DisplayName = "Admin delete notice should require the admin API key")]
    public async Task Test2()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Delete, AdminNoticePath, adminKey: "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }
}
