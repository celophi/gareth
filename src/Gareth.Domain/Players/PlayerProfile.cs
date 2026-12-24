namespace Gareth.Domain.Players;

public sealed record PlayerProfile(string Name, string Comment, Gender Gender, long FavoriteMasterCharacterId)
{
    public static readonly PlayerProfile Unnamed = new(string.Empty, string.Empty, Gender.Unset, 0);

    public IReadOnlyList<long> TitleIds { get; init; } = [];

    public IReadOnlyList<long> StampGroupIds { get; init; } = [];
}
