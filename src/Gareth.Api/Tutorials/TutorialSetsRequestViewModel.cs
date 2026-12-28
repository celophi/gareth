namespace Gareth.Api.Tutorials;

public sealed record TutorialSetsRequestViewModel(IReadOnlyList<TutorialEntryViewModel>? Tutorials);
