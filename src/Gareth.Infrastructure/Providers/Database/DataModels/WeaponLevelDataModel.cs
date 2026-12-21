namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record WeaponLevelDataModel
{
    public int WeaponType { get; init; }

    public int Exp { get; init; }

    public int Level { get; init; }
}
