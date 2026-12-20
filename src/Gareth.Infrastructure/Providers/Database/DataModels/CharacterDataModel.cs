
namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CharacterDataModel
{
    public string CharacterId { get; init; } = string.Empty;

    public long MasterCharacterId { get; init; }

    public int Rarity { get; init; }

    public int Level { get; init; } = 1;

    public int Exp { get; init; }

    public long MasterWeaponId { get; init; }

    public long RegisteredAt { get; init; }

    public List<BalanceDataModel> StatusItems { get; init; } = [];

    public List<long> StrategyIds { get; init; } = [];

    public bool IsLocked { get; init; }

    public int LimitBreakCount { get; init; }
}
