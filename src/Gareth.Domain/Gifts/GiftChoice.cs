using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public sealed record GiftChoice(RewardType RewardType, long ItemId, int MostAtOnce)
{
    public string? Name { get; init; }

    public int Rarity { get; init; }
}
