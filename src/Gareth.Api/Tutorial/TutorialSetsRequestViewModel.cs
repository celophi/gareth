using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Tutorial;

public sealed record TutorialSetsRequestViewModel(IReadOnlyList<TutorialEntryViewModel>? Tutorials);
