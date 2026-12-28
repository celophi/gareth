using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentResetResponseViewModel
{
    public required int Code { get; init; }

    public required TestEquipmentViewModel Equipment { get; init; }

    public required TestItemViewModel Item { get; init; }

    public required TestPointViewModel Point { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
