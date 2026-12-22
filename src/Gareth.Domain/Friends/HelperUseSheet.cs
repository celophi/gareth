using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public sealed class HelperUseSheet(HelperLog log, GameRegion region)
{
    public int UsesOf(AccountNumber friend, DateTimeOffset now) => log.UsesOf(friend, now, region);
}
