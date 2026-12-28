using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminCreateNoticeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    public AdminCreateNoticeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        webApplicationFactory.Mock<IGuidProvider>().Setup(a => a.NewGuid()).Returns(() => Guid.Parse(NoticeId));
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin create notice should store the notice with a trimmed title and UTC times, and return where it is")]
    public async Task Test1()
    {
        Given("a notice with start and end times two hours ahead of UTC");
        var startsAt = new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.FromHours(2));
        TestNoticeChange change = new TestNoticeChange
        {
            Title = "  Opening  ",
            Html = "<p>Hello <strong>Mana</strong></p>",
            StartsAt = startsAt,
            EndsAt = startsAt.AddDays(2),
        };

        When("I create it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Post, AdminPath, change);

        Then("I expect the notice and its address");
        await response.ShouldBeCreatedWithResponseAsync(new TestNoticeRecord
        {
            Id = NoticeId,
            Title = "Opening",
            Html = "<p>Hello <strong>Mana</strong></p>",
            StartsAt = startsAt.ToUniversalTime(),
            EndsAt = startsAt.AddDays(2).ToUniversalTime(),
        });
        response.Headers.Location!.OriginalString.Should().Be(AdminNoticePath);

        Then("I expect it stored");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertNoticeAsync(
                ItShould.Be(new NoticeDataModel
                {
                    Id = NoticeId,
                    Title = "Opening",
                    Html = "<p>Hello <strong>Mana</strong></p>",
                    StartsAtUtc = new DateTime(2026, 12, 26, 7, 0, 0, DateTimeKind.Utc),
                    EndsAtUtc = new DateTime(2026, 12, 28, 7, 0, 0, DateTimeKind.Utc),
                }),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact(DisplayName = "Admin create notice should store only the safe parts of the HTML, and no end when none is given")]
    public async Task Test2()
    {
        Given("a notice with a script and an outside image, without an end");
        TestNoticeChange change = new TestNoticeChange
        {
            Title = "Opening",
            Html = "<p>Safe</p><script>alert(1)</script><img src=\"https://example.org/track.png\">",
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        };

        When("I create it");
        await _httpClient.SendChangeAsAdminAsync(HttpMethod.Post, AdminPath, change);

        Then("I expect neither stored");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertNoticeAsync(
                It.Is<NoticeDataModel>(notice => notice.Html == "<p>Safe</p><img>" && notice.EndsAtUtc == null),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Theory(DisplayName = "Admin create notice should refuse, and not store, a notice with ")]
    [InlineData("no title", 0, 10, 1, "Give the notice a title of at most 160 characters.")]
    [InlineData("a title over 160 characters", 161, 10, 1, "Give the notice a title of at most 160 characters.")]
    [InlineData("HTML over 20,000 characters", 10, 20_001, 1, "Notice HTML must be at most 20000 characters.")]
    [InlineData("an end at its start", 10, 10, 0, "The end time must be later than the start time.")]
    [InlineData("an end before its start", 10, 10, -1, "The end time must be later than the start time.")]
    public async Task Test3(string _, int titleLength, int htmlLength, int minutesLong, string expectedDetail)
    {
        Given("a change with that problem");
        var startsAt = Defaults.UtcNow;
        TestNoticeChange change = new TestNoticeChange
        {
            Title = new string('t', titleLength),
            Html = new string('h', htmlLength),
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(minutesLong),
        };

        When("I create it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Post, AdminPath, change);

        Then("I expect it refused, and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("NoticeInvalid", "The notice is invalid.", expectedDetail);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Admin create notice should require the admin API key")]
    public async Task Test4()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Post, AdminPath, new TestNoticeChange
        {
            Title = "Opening",
            Html = "<p>Hello</p>",
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        }, "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Admin create notice should refuse a notice without a start time")]
    public async Task Test5()
    {
        Given("a notice without a start time");
        using var content = new StringContent("""{"title":"Opening","html":"<p>Hello</p>"}""", System.Text.Encoding.UTF8, "application/json");

        When("I create it");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminPath, content);

        Then("I expect a bad request whose problem says the body could not be read, and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }
}
