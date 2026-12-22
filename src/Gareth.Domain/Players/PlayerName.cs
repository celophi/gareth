using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record PlayerName(AccountNumber Number, string Name)
{
    public UserId UserId => UserId.For(Number);
}
