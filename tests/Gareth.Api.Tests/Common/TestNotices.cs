using System.Net.Http.Headers;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Common;

internal static class TestNotices
{
    public const string NoticeId = "0123456789abcdef0123456789abcdef";
    public const string ImageId = "11111111111111111111111111111111";
    public const string UnusedImageId = "44444444444444444444444444444444";
    public const string NoNotices = "No notices on this server.";
    public const string AdminPath = "/admin/notices";
    public const string AdminNoticePath = AdminPath + "/" + NoticeId;
    public const string AdminImagesPath = AdminNoticePath + "/images";
    public const string ImageUrl = "/web/notice/image/" + NoticeId + "/" + ImageId;
    public const string UnsafeHtml =
        "<h2>Pictures</h2><script>alert(1)</script><p onclick=\"alert(2)\">Safe</p><a href=\"javascript:alert(3)\">bad</a>" +
        "<a href=\"https://example.org\">good</a><img src=\"https://example.org/track.png\">" +
        "<img src=\"/web/notice/image/22222222222222222222222222222222/33333333333333333333333333333333\">" +
        "<img src=\"" + ImageUrl + "\" alt=\"local\">";

    public static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 0];

    public static NoticeDataModel Notice() => new()
    {
        Id = NoticeId,
        Title = "Holiday notice",
        Html = "<p>Enjoy the event.</p>",
        StartsAtUtc = Defaults.UtcNow.UtcDateTime.AddDays(-1),
    };

    public static NoticeImageDataModel Image() => new()
    {
        Id = ImageId,
        NoticeId = NoticeId,
        ContentType = "image/png",
        Data = Png,
    };

    public static void SetUpNotice(this Mock<IGameDatabaseProvider> mock, Func<NoticeDataModel?> notice, params string[] imageIds)
    {
        mock.Setup(a => a.GetNoticeAsync(NoticeId, It.IsAny<CancellationToken>())).ReturnsAsync(notice);
        mock.Setup(a => a.ListNoticeImageIdsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        mock.Setup(a => a.ListNoticeImageIdsAsync(NoticeId, It.IsAny<CancellationToken>())).ReturnsAsync([.. imageIds]);
    }

    public static void SetUpActiveNotices(this Mock<IGameDatabaseProvider> mock, params NoticeDataModel[] notices)
    {
        mock.SetUpNotice(() => null, ImageId);
        mock.Setup(a => a.ListActiveNoticesAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        mock.Setup(a => a.ListActiveNoticesAsync(Defaults.UtcNow.UtcDateTime, It.IsAny<CancellationToken>())).ReturnsAsync([.. notices]);
    }

    public static void ShouldBeSafe(this string html)
    {
        html.Should().Contain("<h2>Pictures</h2>").And.Contain("<p>Safe</p>").And.Contain("https://example.org\"").And.Contain(ImageUrl);
        html.Should().NotContain("<script").And.NotContain("onclick").And.NotContain("javascript:")
            .And.NotContain("track.png").And.NotContain("22222222222222222222222222222222");
    }

    public static ByteArrayContent ImageContent(byte[] data, string contentType)
    {
        var content = new ByteArrayContent(data);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return content;
    }

    public static async Task<HttpResponseMessage> SendAsAdminAsync(
        this HttpClient httpClient, HttpMethod method, string path, HttpContent? content = null, string adminKey = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add(AdminHeaders.ApiKey, adminKey);
        return await httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> SendChangeAsAdminAsync(
        this HttpClient httpClient, HttpMethod method, string path, TestNoticeChange change, string adminKey = Defaults.AdminKey) =>
        httpClient.SendAsAdminAsync(method, path, JsonContent.Create(change), adminKey);
}
