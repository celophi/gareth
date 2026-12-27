using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public interface IPlayerFileProvider
{
    string Write(Player player);

    Player Read(AccountNumber number, string json);
}
