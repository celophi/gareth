using Ganss.Xss;
using Gareth.Domain.Notices;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.NoticeHtml;

internal sealed class NoticeHtmlProvider : INoticeHtmlProvider
{
    private static readonly string[] Tags =
    [
        "h1", "h2", "h3", "h4", "p", "br", "hr", "div", "span",
        "strong", "b", "em", "i", "u", "s", "code", "pre",
        "ul", "ol", "li", "blockquote", "a", "img",
        "table", "thead", "tbody", "tr", "th", "td",
    ];

    private static readonly string[] Attributes = ["href", "src", "alt", "title", "colspan", "rowspan"];

    private static readonly string[] AddressAttributes = ["href", "src"];

    public string Clean(string html, string noticeId, IReadOnlySet<string> imageIds)
    {
        var options = HtmlSanitizerOptions.Empty();
        options.AllowedTags.UnionWith(Tags);
        options.AllowedAttributes.UnionWith(Attributes);
        options.UriAttributes.UnionWith(AddressAttributes);
        options.AllowedSchemes.Add(Uri.UriSchemeHttps);

        var ownImages = imageIds.Select(imageId => NoticeImage.PathOf(noticeId, imageId)).ToHashSet(StringComparer.Ordinal);
        var sanitizer = new HtmlSanitizer(options);
        sanitizer.FilterUrl += (_, args) =>
        {
            var isAllowed = args.Tag.LocalName.ToLowerInvariant() switch
            {
                "a" => Uri.TryCreate(args.OriginalUrl, UriKind.Absolute, out var link) && link.Scheme == Uri.UriSchemeHttps,
                "img" => ownImages.Contains(args.OriginalUrl),
                _ => false,
            };
            args.SanitizedUrl = isAllowed ? args.SanitizedUrl : null;
        };

        return sanitizer.Sanitize(html);
    }
}
