using Gareth.Domain.Notices;

namespace Gareth.Application.Notices;

public interface INoticeService
{
    Task<IReadOnlyList<Notice>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PublishedNotice>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<Notice> GetAsync(string id, CancellationToken cancellationToken = default);

    Task<PublishedNotice?> FindActiveAsync(string id, CancellationToken cancellationToken = default);

    Task<Notice> CreateAsync(NoticeDraft draft, CancellationToken cancellationToken = default);

    Task<Notice> UpdateAsync(string id, NoticeDraft draft, CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);

    Task<NoticeImage> UploadImageAsync(string noticeId, string? contentType, byte[] data, CancellationToken cancellationToken = default);

    Task<NoticeImage> GetActiveImageAsync(string noticeId, string imageId, CancellationToken cancellationToken = default);
}
