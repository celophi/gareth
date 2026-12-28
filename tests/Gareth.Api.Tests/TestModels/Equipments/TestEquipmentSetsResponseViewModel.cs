using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentSetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestEquipmentViewModel Equipment { get; init; }
}
