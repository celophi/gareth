using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Characters;

public sealed record CharacterRefineRequestViewModel(string? CharacterId, IReadOnlyList<ItemStructViewModel>? Items);
