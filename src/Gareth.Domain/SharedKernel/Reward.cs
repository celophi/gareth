namespace Gareth.Domain.SharedKernel;

public sealed record Reward(RewardType Type, long ItemId, int Quantity)
{
    public Reward Times(int count) => this with { Quantity = Quantity * count };
}
