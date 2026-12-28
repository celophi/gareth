using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Tests.Common;

internal static class TestNotices
{
    public const string NoticeId = "0123456789abcdef0123456789abcdef";
    public const string ImageId = "11111111111111111111111111111111";
    public const string UnusedImageId = "44444444444444444444444444444444";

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
        Data = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 0],
    };
}
