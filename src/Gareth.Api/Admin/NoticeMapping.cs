using Gareth.Domain.Notices;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class NoticeMapping
{
    public static NoticeRecord ToRecord(this Notice notice) =>
        new(notice.Id, notice.Title, notice.Html, notice.StartsAt, notice.EndsAt);

    public static NoticeDraft ToDraft(this NoticeChange change) =>
        new(change.Title, change.Html, change.StartsAt, change.EndsAt);
}
