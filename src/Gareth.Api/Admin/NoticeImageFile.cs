using Gareth.Domain.Notices;

namespace Gareth.Api.Admin;

public sealed record NoticeImageFile(string? ContentType, byte[] Data)
{
    private const int BufferSize = 64 * 1024;

    public static async Task<NoticeImageFile> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        EnsureFits(request.ContentLength ?? 0);

        using var content = new MemoryStream();
        var buffer = new byte[BufferSize];
        int read;
        while ((read = await request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            EnsureFits(content.Length + read);
            content.Write(buffer, 0, read);
        }

        return new NoticeImageFile(request.ContentType, content.ToArray());
    }

    private static void EnsureFits(long size)
    {
        if (size > NoticeImage.MaxBytes)
        {
            throw new BadHttpRequestException($"A notice image must be at most {NoticeImage.MaxBytes} bytes.", StatusCodes.Status413PayloadTooLarge);
        }
    }
}
