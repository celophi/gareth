using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Notices;

public sealed record Notice(
    string Id,
    string Title,
    string Html,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt)
{
    public const int MaxTitleLength = 160;
    public const int MaxHtmlLength = 20_000;
    public const int MaxImages = 10;

    public static Notice Write(string id, NoticeDraft draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Title) || draft.Title.Length > MaxTitleLength)
        {
            throw Invalid($"Give the notice a title of at most {MaxTitleLength} characters.");
        }

        if (draft.Html is null || draft.Html.Length > MaxHtmlLength)
        {
            throw Invalid($"Notice HTML must be at most {MaxHtmlLength} characters.");
        }

        if (draft.StartsAt == default)
        {
            throw Invalid("Give the notice a start time.");
        }

        if (draft.EndsAt <= draft.StartsAt)
        {
            throw Invalid("The end time must be later than the start time.");
        }

        return new Notice(id, draft.Title.Trim(), draft.Html, draft.StartsAt.ToUniversalTime(), draft.EndsAt?.ToUniversalTime());
    }

    public bool IsActiveAt(DateTimeOffset now) => StartsAt <= now && !(EndsAt <= now);

    public bool Shows(string imageId) => Html.Contains(NoticeImage.PathOf(Id, imageId), StringComparison.Ordinal);

    public NoticeImage Attach(string imageId, string? contentType, byte[] data, int imageCount) =>
        imageCount < MaxImages
            ? NoticeImage.Upload(imageId, Id, contentType, data)
            : throw Invalid($"A notice can have at most {MaxImages} images. Remove one from the text and save, then upload again.");

    internal static GameException Invalid(string reason) => new(GameErrorType.NoticeInvalid, reason);
}
