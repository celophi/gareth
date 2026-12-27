using Gareth.Domain.Notices;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class NoticeRepository(IGameDatabaseProvider database) : INoticeRepository
{
    public async Task<IReadOnlyList<Notice>> ListAsync(CancellationToken cancellationToken = default) =>
        [.. (await database.ListNoticesAsync(cancellationToken)).Select(Unmap)];

    public async Task<IReadOnlyList<Notice>> ListActiveAsync(DateTimeOffset now, CancellationToken cancellationToken = default) =>
        [.. (await database.ListActiveNoticesAsync(now.UtcDateTime, cancellationToken)).Select(Unmap)];

    public async Task<Notice?> GetAsync(string id, CancellationToken cancellationToken = default) =>
        await database.GetNoticeAsync(id, cancellationToken) is { } notice ? Unmap(notice) : null;

    public Task CreateAsync(Notice notice, CancellationToken cancellationToken = default) =>
        database.InsertNoticeAsync(Map(notice), cancellationToken);

    public Task<bool> ReplaceAsync(Notice notice, CancellationToken cancellationToken = default) =>
        database.ReplaceNoticeAsync(Map(notice), cancellationToken);

    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        database.DeleteNoticeAsync(id, cancellationToken);

    public Task AddImageAsync(NoticeImage image, CancellationToken cancellationToken = default) =>
        database.InsertNoticeImageAsync(
            new NoticeImageDataModel
            {
                Id = image.Id,
                NoticeId = image.NoticeId,
                ContentType = image.ContentType,
                Data = image.Data,
            },
            cancellationToken);

    public Task DeleteImagesAsync(string noticeId, IReadOnlyList<string> imageIds, CancellationToken cancellationToken = default) =>
        database.DeleteNoticeImagesAsync(noticeId, imageIds, cancellationToken);

    public async Task<NoticeImage?> GetImageAsync(string noticeId, string imageId, CancellationToken cancellationToken = default) =>
        await database.GetNoticeImageAsync(noticeId, imageId, cancellationToken) is { } image
            ? new NoticeImage(image.Id, image.NoticeId, image.ContentType, image.Data)
            : null;

    public async Task<IReadOnlySet<string>> GetImageIdsAsync(string noticeId, CancellationToken cancellationToken = default) =>
        (await database.ListNoticeImageIdsAsync(noticeId, cancellationToken)).ToHashSet(StringComparer.Ordinal);

    private static NoticeDataModel Map(Notice notice) => new()
    {
        Id = notice.Id,
        Title = notice.Title,
        Html = notice.Html,
        StartsAtUtc = notice.StartsAt.UtcDateTime,
        EndsAtUtc = notice.EndsAt?.UtcDateTime,
    };

    private static Notice Unmap(NoticeDataModel data) => new(
        data.Id,
        data.Title,
        data.Html,
        new DateTimeOffset(data.StartsAtUtc, TimeSpan.Zero),
        data.EndsAtUtc is { } endsAt ? new DateTimeOffset(endsAt, TimeSpan.Zero) : null);
}
