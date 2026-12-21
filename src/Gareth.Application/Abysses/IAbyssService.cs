using Gareth.Domain.Abysses;
using Gareth.Domain.Players;

namespace Gareth.Application.Abysses;

public interface IAbyssService
{
    Task<AbyssRecord> StartAsync(UserId userId, long masterAbyssId);

    Task<AbyssRecord> GiveUpAsync(UserId userId, long masterAbyssId);

    Task<(AbyssRecord Abyss, int Gems)> RecoverAsync(UserId userId, long masterAbyssId, int quantity);
}
