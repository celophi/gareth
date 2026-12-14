using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;

namespace Gareth.Api.Tutorial;

public record TutorialSetsRequestViewModel(IReadOnlyList<TutorialEntryViewModel>? Tutorials);
