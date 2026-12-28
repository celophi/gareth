using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterEquipResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestEquipmentViewModel> Equipments { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
