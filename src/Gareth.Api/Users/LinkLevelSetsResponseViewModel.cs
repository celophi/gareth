using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record LinkLevelSetsResponseViewModel(int Code, IReadOnlyList<LinkLevelStructViewModel> UpdatedLinkLevels);
