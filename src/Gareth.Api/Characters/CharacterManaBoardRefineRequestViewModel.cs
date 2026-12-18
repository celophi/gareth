namespace Gareth.Api.Characters;

public sealed record CharacterManaBoardRefineRequestViewModel(
    string? CharacterId,
    IReadOnlyList<long>? MasterManaBoardPanelIds,
    bool? UseGem);
