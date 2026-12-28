using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record ObtainableMasterInfo(long MasterId, string? Name, int Rarity, ReleaseWindow Release);
