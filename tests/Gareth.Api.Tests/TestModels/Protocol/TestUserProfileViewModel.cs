namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestUserProfileViewModel
{
    public required long UserId { get; init; }

    public required string Name { get; init; }

    public required TestUserRankViewModel Rank { get; init; }

    public required long FavoriteMasterCharacterId { get; init; }

    public required long MasterUserTitleId { get; init; }

    public required long LoginAt { get; init; }

    public required long RegisteredAt { get; init; }

    public required long LastUpdatedAt { get; init; }
}
