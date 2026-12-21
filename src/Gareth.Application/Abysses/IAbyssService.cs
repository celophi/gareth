using Gareth.Domain.Players;

namespace Gareth.Application.Abysses;

public interface IAbyssService
{
    Task<AbyssRecord> StartAsync(string? userId, long masterAbyssId);

    Task<AbyssRecord> GiveUpAsync(string? userId, long masterAbyssId);

    Task<(AbyssRecord Abyss, int Gems)> RecoverAsync(string? userId, long masterAbyssId, int quantity);
}
