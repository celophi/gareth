namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestNoticeRecord
{
    public required string Id { get; init; }

    public required string Title { get; init; }

    public required string Html { get; init; }

    public required DateTimeOffset StartsAt { get; init; }

    public required DateTimeOffset? EndsAt { get; init; }
}
