namespace Gareth.Domain.Players;

public sealed record Stamina(int Quantity, int MaxQuantity, DateTimeOffset LastUpdatedAt)
{
    public static Stamina Full(int maxQuantity, DateTimeOffset at) => new(maxQuantity, maxQuantity, at);
}
