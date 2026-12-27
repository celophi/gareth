namespace Gareth.Shared;

public sealed record AccountBalanceSummary(long UserId, string? Name, int Lucre, int FreeCrystals)
{
    public int SpellShards { get; init; }

    public int AllyEchoHarvestTickets { get; init; }
    public int LoginDays { get; init; }

    public IReadOnlyList<EventPointSummary> EventPoints { get; init; } = Array.Empty<EventPointSummary>();

    public long PlayerVersion { get; init; }

    public IReadOnlyList<TraderPointSummary> TraderPoints { get; init; } = Array.Empty<TraderPointSummary>();

    public IReadOnlyList<UpgradeItemSummary> UpgradeItems { get; init; } = Array.Empty<UpgradeItemSummary>();
}
