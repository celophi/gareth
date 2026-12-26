using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Invites;

public sealed record Invitee(AccountNumber Number, IReadOnlySet<long> ClearedChapterIds);
