namespace Gareth.Api.Characters;

public record CharacterManaBoardRefineRequestViewModel(
    string? CharacterId,
    IReadOnlyList<long>? MasterManaBoardPanelIds,
    bool? UseGem);
