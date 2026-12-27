namespace Gareth.Application.Inventories;

public sealed record PlayerBalances(
    long UserId,
    string? Name,
    int Lucre,
    int FreeCrystals,
    IReadOnlyList<TraderPointBalance> TraderPoints,
    IReadOnlyList<UpgradeItemBalance> UpgradeItems)
{
    public IReadOnlyList<EventPointBalance> EventPoints { get; init; } = [];

    public long PlayerVersion { get; init; }
}
