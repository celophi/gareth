using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record LinkLevelSetsRequestViewModel(IReadOnlyList<LinkLevelStructViewModel?>? LinkLevels);
