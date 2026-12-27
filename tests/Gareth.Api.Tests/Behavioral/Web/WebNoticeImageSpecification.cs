using System.Net;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Web;

public sealed class WebNoticeImageSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    private NoticeDataModel? _notice = Notice();

    public WebNoticeImageSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(() => _notice, ImageId);
        webApplicationFactory.Mock<TimeProvider>().Setup(a => a.GetUtcNow()).Returns(() => Defaults.UtcNow);
        _gameDatabaseProviderMock.Setup(a => a.GetNoticeImageAsync(NoticeId, ImageId, It.IsAny<CancellationToken>())).ReturnsAsync(Image());
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Web notice image should serve or hide the image by its notice's schedule, ")]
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

        When("I get its image");
        var response = await _httpClient.GetAsync(ImageUrl, TestContext.Current.CancellationToken);

        Then("I expect the image, or not found");
        response.ShouldHaveStatusCode(isShown ? HttpStatusCode.OK : HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "Web notice image should serve the uploaded bytes with their type")]
    public async Task Test2()
    {
        When("I get the image of an active notice");
        var response = await _httpClient.GetAsync(ImageUrl, TestContext.Current.CancellationToken);

        Then("I expect the PNG as it was uploaded");
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        (await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)).Should().Equal(Png);
        response.Headers.GetValues("X-Content-Type-Options").Single().Should().Be("nosniff");
    }

    [Theory(DisplayName = "Web notice image should return not found when ")]
    [InlineData("the notice doesn't exist", false, ImageUrl)]
    [InlineData("the notice has no such image", true, "/web/notice/image/" + NoticeId + "/unknown")]
    public async Task Test3(string _, bool hasNotice, string path)
    {
        Given("a database without the notice or the image");
        _notice = hasNotice ? Notice() : null;

        When("I get the image");
        var response = await _httpClient.GetAsync(path, TestContext.Current.CancellationToken);

        Then("I expect not found");
        response.ShouldBeNotFound();
    }
}
