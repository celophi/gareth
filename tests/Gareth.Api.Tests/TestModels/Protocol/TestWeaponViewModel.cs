namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestWeaponViewModel
{
    public required long MasterWeaponId { get; init; }

    public required long RegisteredAt { get; init; }
}
