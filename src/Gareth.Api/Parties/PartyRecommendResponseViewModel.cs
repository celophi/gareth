using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Parties;

public sealed record PartyRecommendResponseViewModel(
    int Code,
    PartyStructViewModel Party,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<MemoryGemStructViewModel> MemoryGems);
