using Gareth.Domain.Providers;

namespace Gareth.Domain.Notices;

public sealed record CleanHtml
{
    private CleanHtml(string value) => Value = value;

    public string Value { get; }

    public static CleanHtml Of(Notice notice, IReadOnlySet<string> imageIds, INoticeHtmlProvider noticeHtmlProvider) =>
        new(noticeHtmlProvider.Clean(notice.Html, notice.Id, imageIds));
}
