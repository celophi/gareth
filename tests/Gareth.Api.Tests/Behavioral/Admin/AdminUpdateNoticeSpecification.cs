using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminUpdateNoticeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    private NoticeDataModel? _notice = Notice();
    private bool _isReplaced = true;

    public AdminUpdateNoticeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(() => _notice, ImageId);
        _gameDatabaseProviderMock.Setup(a => a.ReplaceNoticeAsync(It.IsAny<NoticeDataModel>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _isReplaced);
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin update notice should replace the saved notice and return it")]
    public async Task Test1()
    {
        Given("a change of everything but the id");
        TestNoticeChange change = new TestNoticeChange
        {
            Title = " Revised ",
            Html = "<h2>New body</h2>",
            StartsAt = Defaults.UtcNow,
            EndsAt = Defaults.UtcNow.AddHours(1),
        };

        When("I save it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, change);

        Then("I expect the changed notice returned and stored");
        await response.ShouldBeOkWithResponseAsync(
            new TestNoticeRecord
            {
                Id = NoticeId,
                Title = "Revised",
                Html = "<h2>New body</h2>",
                StartsAt = Defaults.UtcNow,
                EndsAt = Defaults.UtcNow.AddHours(1),
            });
        _gameDatabaseProviderMock.Verify(
            a => a.ReplaceNoticeAsync(
                ItShould.Be(new NoticeDataModel
                {
                    Id = NoticeId,
                    Title = "Revised",
                    Html = "<h2>New body</h2>",
                    StartsAtUtc = Defaults.UtcNow.UtcDateTime,
                    EndsAtUtc = Defaults.UtcNow.UtcDateTime.AddHours(1),
                }),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact(DisplayName = "Admin update notice should keep formatting and the notice's own images, and remove scripts, outside images and other notices' images")]
    public async Task Test2()
    {
        Given("HTML with all of those");
        TestNoticeChange change = new TestNoticeChange { Title = "Pictures", Html = UnsafeHtml, StartsAt = Defaults.UtcNow, EndsAt = null };

        When("I save it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, change);

        Then("I expect only the safe parts");
        (await response.ReadContentAsAsync<TestNoticeRecord>()).Html.ShouldBeSafe();
    }

    [Theory(DisplayName = "Admin update notice should refuse, and not store, a change with ")]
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

        When("I save it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, change);

        Then("I expect it refused, and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("NoticeInvalid", "The notice is invalid.", expectedDetail);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Admin update notice should return not found for a notice that ")]
    [InlineData("doesn't exist", false)]
    [InlineData("is deleted while it is being saved", true)]
    public async Task Test4(string _, bool isFoundFirst)
    {
        Given("a notice that can't be replaced");
        _notice = isFoundFirst ? Notice() : null;
        _isReplaced = false;

        When("I save a change to it");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, new TestNoticeChange
        {
            Title = "Revised",
            Html = "<p>Body</p>",
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        });

        Then("I expect not found");
        response.ShouldBeNotFound();
    }

    [Fact(DisplayName = "Admin update notice should require the admin API key")]
    public async Task Test5()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, new TestNoticeChange
        {
            Title = "Revised",
            Html = "<p>Body</p>",
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        }, "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }

    [Theory(DisplayName = "Admin update notice should delete the notice's images its text no longer shows, ")]
    [InlineData("keeping the one it shows", "<img src=\"" + ImageUrl + "\" alt=\"\">", new[] { UnusedImageId })]
    [InlineData("which is all of them when it shows none", "<p>No pictures</p>", new[] { ImageId, UnusedImageId })]
    public async Task Test6(string _, string html, string[] expectedIds)
    {
        Given("a notice with two images");
        _gameDatabaseProviderMock.SetUpNotice(() => _notice, ImageId, UnusedImageId);

        When("I save its text");
        var response = await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, new TestNoticeChange
        {
            Title = "Pictures",
            Html = html,
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        });

        Then("I expect the others deleted");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(
            a => a.DeleteNoticeImagesAsync(NoticeId, It.Is<IReadOnlyList<string>>(ids => ids.SequenceEqual(expectedIds)), It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Theory(DisplayName = "Admin update notice should delete no image when ")]
    [InlineData("the text shows them all", true, "<img src=\"" + ImageUrl + "\" alt=\"\">")]
    [InlineData("the notice was deleted while it was being saved", false, "<p>No pictures</p>")]
    public async Task Test7(string _, bool isReplaced, string html)
    {
        Given("a notice with one image");
        _isReplaced = isReplaced;

        When("I save its text");
        await _httpClient.SendChangeAsAdminAsync(HttpMethod.Put, AdminNoticePath, new TestNoticeChange
        {
            Title = "Pictures",
            Html = html,
            StartsAt = Defaults.UtcNow,
            EndsAt = null,
        });

        Then("I expect no image deleted");
        _gameDatabaseProviderMock.Verify(
            a => a.DeleteNoticeImagesAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Never());
    }
}
