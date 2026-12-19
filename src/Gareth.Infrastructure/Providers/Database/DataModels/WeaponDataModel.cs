namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record WeaponDataModel
{
    public long MasterWeaponId { get; init; }

    public long RegisteredAt { get; init; }
}
