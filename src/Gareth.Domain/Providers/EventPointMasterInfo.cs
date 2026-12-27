using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public sealed record EventPointMasterInfo(long MasterPointId, string ReleaseLabel, bool IsHard, ReleaseWindow Release);
