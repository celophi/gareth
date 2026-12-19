using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Characters;

public sealed record CharacterStatusRefineRequestViewModel(string? CharacterId, IReadOnlyList<ItemStructViewModel>? StatusItems);
