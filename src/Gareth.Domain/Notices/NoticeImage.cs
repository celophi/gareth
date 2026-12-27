namespace Gareth.Domain.Notices;

public sealed record NoticeImage(string Id, string NoticeId, string ContentType, byte[] Data)
{
    public const int MaxBytes = 2 * 1024 * 1024;

    private const int WebPNameOffset = 8;

    public string Path => PathOf(NoticeId, Id);

    public static string PathOf(string noticeId, string imageId) => $"/web/notice/image/{noticeId}/{imageId}";

    public static NoticeImage Upload(string id, string noticeId, string? contentType, byte[] data)
    {
        var type = contentType?.Split(';', 2)[0].Trim().ToLowerInvariant();
        var isThatType = type switch
        {
            "image/png" => data.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]),
            "image/jpeg" => data.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xff, 0xd8, 0xff]),
            "image/webp" => data.AsSpan().StartsWith("RIFF"u8) && data.AsSpan(Math.Min(WebPNameOffset, data.Length)).StartsWith("WEBP"u8),
            _ => throw Notice.Invalid("Upload a PNG, JPEG, or WebP image."),
        };

        return isThatType ? new NoticeImage(id, noticeId, type, data) : throw Notice.Invalid("The file does not match its image type.");
    }
}
