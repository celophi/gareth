using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Abysses;

public sealed record AbyssGiveupResponseViewModel(
    int Code, AbyssStructViewModel Abyss, IReadOnlyList<AbyssCharacterStructViewModel> AbyssCharacters);
