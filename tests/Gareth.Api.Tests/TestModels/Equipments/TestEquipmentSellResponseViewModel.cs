using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentSellResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
