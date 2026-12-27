using Gareth.Domain.Notices;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Notices;

internal sealed class NoticeService(
    INoticeRepository noticeRepository,
    INoticeHtmlProvider noticeHtmlProvider,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : INoticeService
{
    public async Task<IReadOnlyList<Notice>> ListAsync(CancellationToken cancellationToken = default) =>
        await CleanAllAsync(await noticeRepository.ListAsync(cancellationToken), cancellationToken);

    public async Task<IReadOnlyList<Notice>> ListActiveAsync(CancellationToken cancellationToken = default) =>
        await CleanAllAsync(await noticeRepository.ListActiveAsync(timeProvider.GetUtcNow(), cancellationToken), cancellationToken);

    public async Task<Notice> GetAsync(string id, CancellationToken cancellationToken = default) =>
        await CleanAsync(await ExistingAsync(id, cancellationToken), cancellationToken);

    public async Task<Notice?> FindActiveAsync(string id, CancellationToken cancellationToken = default) =>
        await noticeRepository.GetAsync(id, cancellationToken) is { } notice && notice.IsActiveAt(timeProvider.GetUtcNow())
            ? await CleanAsync(notice, cancellationToken)
            : null;

    public async Task<Notice> CreateAsync(NoticeDraft draft, CancellationToken cancellationToken = default)
    {
        var notice = Clean(Notice.Write(NewId(), draft), new HashSet<string>());
        await noticeRepository.CreateAsync(notice, cancellationToken);

        return notice;
    }

    public async Task<Notice> UpdateAsync(string id, NoticeDraft draft, CancellationToken cancellationToken = default)
    {
        var written = Notice.Write(id, draft);
        var imageIds = await noticeRepository.GetImageIdsAsync(id, cancellationToken);
        var notice = Clean(written, imageIds);
        if (!await noticeRepository.ReplaceAsync(notice, cancellationToken))
        {
            throw NotFound(id);
        }

        var unused = imageIds.Where(imageId => !notice.Shows(imageId)).ToList();
        if (unused.Count > 0)
        {
            await noticeRepository.DeleteImagesAsync(id, unused, cancellationToken);
        }

        return notice;
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!await noticeRepository.DeleteAsync(id, cancellationToken))
        {
            throw NotFound(id);
        }
    }

    public async Task<NoticeImage> UploadImageAsync(
        string noticeId, string? contentType, byte[] data, CancellationToken cancellationToken = default)
    {
        var notice = await ExistingAsync(noticeId, cancellationToken);
        var imageIds = await noticeRepository.GetImageIdsAsync(noticeId, cancellationToken);
        var image = notice.Attach(NewId(), contentType, data, imageIds.Count);
        await noticeRepository.AddImageAsync(image, cancellationToken);

        return image;
    }

    public async Task<NoticeImage> GetActiveImageAsync(string noticeId, string imageId, CancellationToken cancellationToken = default)
    {
        var notice = await noticeRepository.GetAsync(noticeId, cancellationToken);
        var isShown = notice?.IsActiveAt(timeProvider.GetUtcNow()) ?? false;

        return (isShown ? await noticeRepository.GetImageAsync(noticeId, imageId, cancellationToken) : null)
            ?? throw new GameException(GameErrorType.NoticeImageNotFound, $"Notice {noticeId} shows no image {imageId} now.");
    }

    private async Task<IReadOnlyList<Notice>> CleanAllAsync(IReadOnlyList<Notice> notices, CancellationToken cancellationToken)
    {
        var clean = new List<Notice>(notices.Count);
        foreach (var notice in notices)
        {
            clean.Add(await CleanAsync(notice, cancellationToken));
        }

        return clean;
    }

    private async Task<Notice> CleanAsync(Notice notice, CancellationToken cancellationToken) =>
        Clean(notice, await noticeRepository.GetImageIdsAsync(notice.Id, cancellationToken));

    private Notice Clean(Notice notice, IReadOnlySet<string> imageIds) =>
        notice with { Html = noticeHtmlProvider.Clean(notice.Html, notice.Id, imageIds) };

    private async Task<Notice> ExistingAsync(string id, CancellationToken cancellationToken) =>
        await noticeRepository.GetAsync(id, cancellationToken) ?? throw NotFound(id);

    private string NewId() => guidProvider.NewGuid().ToString("N");

    private static GameException NotFound(string id) => new(GameErrorType.NoticeNotFound, $"No notice has the id {id}.");
}
