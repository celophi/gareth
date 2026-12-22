using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public sealed record HelperUse(AccountNumber Friend, int Count, DateTimeOffset LastUsedAt);
