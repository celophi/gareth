namespace Gareth.Api.Tutorial;

public sealed record TutorialSetsRequestViewModel(IReadOnlyList<TutorialEntryViewModel>? Tutorials);
