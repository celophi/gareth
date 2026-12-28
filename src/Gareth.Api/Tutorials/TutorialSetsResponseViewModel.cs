using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Tutorials;

public sealed record TutorialSetsResponseViewModel(
    int Code,
    IReadOnlyList<TutorialStructViewModel> UpdatedTutorials,
    RewardStructViewModel Reward);
