namespace Gareth.Domain.Players;

public sealed record PossessionExtensions(int Characters, int MemoryGems, int Equipments)
{
    public static PossessionExtensions None { get; } = new(0, 0, 0);
}
