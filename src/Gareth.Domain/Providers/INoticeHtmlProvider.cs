namespace Gareth.Domain.Providers;

public interface INoticeHtmlProvider
{
    string Clean(string html, string noticeId, IReadOnlySet<string> imageIds);
}
