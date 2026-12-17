using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;

namespace Gareth.Api.Tutorial;

public sealed record TutorialSetsResponseViewModel(
    int Code,
    IReadOnlyList<TutorialStructViewModel> UpdatedTutorials,
    RewardStructViewModel Reward);
