using System.Net;
using System.Net.Http.Headers;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestNotices;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminUploadNoticeImageSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly HttpClient _httpClient;

    public AdminUploadNoticeImageSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock.SetUpNotice(Notice, ImageId);
        webApplicationFactory.Mock<IGuidProvider>().Setup(a => a.NewGuid()).Returns(() => Guid.Parse(ImageId));
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Admin upload notice image should store and return the address of ")]
    [InlineData("a PNG", "image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 0 })]
    [InlineData("a JPEG", "image/jpeg", new byte[] { 0xff, 0xd8, 0xff, 0 })]
    [InlineData("a WebP", "image/webp", new byte[] { 82, 73, 70, 70, 0, 0, 0, 0, 87, 69, 66, 80 })]
    public async Task Test1(string _, string contentType, byte[] data)
    {
        When("I upload the image");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, ImageContent(data, contentType));

        Then("I expect its address, and its bytes stored unchanged");
        await response.ShouldBeOkWithResponseAsync(new TestNoticeImageUpload { Url = ImageUrl });
        _gameDatabaseProviderMock.Verify(
            a => a.InsertNoticeImageAsync(
                ItShould.Be(new NoticeImageDataModel { Id = ImageId, NoticeId = NoticeId, ContentType = contentType, Data = data }),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Theory(DisplayName = "Admin upload notice image should refuse, and not store, ")]
    [InlineData("another kind of image", "image/gif", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, "Upload a PNG, JPEG, or WebP image.")]
    [InlineData("a file that isn't a PNG", "image/png", new byte[] { 1, 2, 3 }, "The file does not match its image type.")]
    [InlineData("a file that isn't a JPEG", "image/jpeg", new byte[] { 1, 2, 3 }, "The file does not match its image type.")]
    [InlineData("a file that isn't a WebP", "image/webp", new byte[] { 1, 2, 3 }, "The file does not match its image type.")]
    public async Task Test2(string _, string contentType, byte[] data, string expectedDetail)
    {
        When("I upload the file");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, ImageContent(data, contentType));

        Then("I expect it refused, and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("NoticeInvalid", "The notice is invalid.", expectedDetail);
        VerifyNothingStored();
    }

    [Theory(DisplayName = "Admin upload notice image should refuse, and not store, an image over 2 MB when its length is ")]
    [InlineData("given", true)]
    [InlineData("not given", false)]
    public async Task Test3(string _, bool isLengthGiven)
    {
        Given("a PNG one byte too long");
        var data = new byte[(2 * 1024 * 1024) + 1];
        Png.CopyTo(data, 0);
        using HttpContent content = isLengthGiven ? ImageContent(data, "image/png") : new UnknownLengthContent(data);

        When("I upload it");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, content);

        Then("I expect it refused as too large, and nothing stored");
        response.ShouldHaveStatusCode(HttpStatusCode.RequestEntityTooLarge);
        VerifyNothingStored();
    }

    [Fact(DisplayName = "Admin upload notice image should refuse an eleventh image")]
    public async Task Test4()
    {
        Given("a notice with ten images");
        _gameDatabaseProviderMock.SetUpNotice(Notice, [.. Enumerable.Range(1, 10).Select(number => $"image-{number}")]);

        When("I upload another");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, ImageContent(Png, "image/png"));

        Then("I expect it refused, and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "NoticeInvalid", "The notice is invalid.", "A notice can have at most 10 images. Remove one from the text and save, then upload again.");
        VerifyNothingStored();
    }

    [Fact(DisplayName = "Admin upload notice image should return not found, and store nothing, for a notice that doesn't exist")]
    public async Task Test5()
    {
        Given("no notice with that id");
        _gameDatabaseProviderMock.SetUpNotice(() => null);

        When("I upload an image");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, ImageContent(Png, "image/png"));

        Then("I expect not found, and nothing stored");
        response.ShouldBeNotFound();
        VerifyNothingStored();
    }

    [Fact(DisplayName = "Admin upload notice image should require the admin API key")]
    public async Task Test6()
    {
        When("I send the request with the wrong key");
        var response = await _httpClient.SendAsAdminAsync(HttpMethod.Post, AdminImagesPath, ImageContent(Png, "image/png"), "wrong");

        Then("I expect it refused before the database is used");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _gameDatabaseProviderMock.VerifyNoOtherCalls();
    }

    private void VerifyNothingStored() =>
        _gameDatabaseProviderMock.Verify(a => a.InsertNoticeImageAsync(It.IsAny<NoticeImageDataModel>(), It.IsAny<CancellationToken>()), Times.Never());

    private sealed class UnknownLengthContent : HttpContent
    {
        private readonly byte[] _data;

        public UnknownLengthContent(byte[] data)
        {
            _data = data;
            Headers.ContentType = new MediaTypeHeaderValue("image/png");
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context) => await stream.WriteAsync(_data);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
