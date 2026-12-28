namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestWeaponLevelViewModel
{
    public required int WeaponType { get; init; }

    public required int Exp { get; init; }

    public required int Level { get; init; }
}
