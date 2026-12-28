using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentRefineResponseViewModel
{
    public required int Code { get; init; }

    public required TestEquipmentViewModel Equipment { get; init; }

    public required IReadOnlyList<TestEquipmentSubOptionViewModel> SubOptions { get; init; }

    public required IReadOnlyList<TestItemViewModel> Items { get; init; }

    public required TestPointViewModel Point { get; init; }

    public required int SuccessStatus { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
