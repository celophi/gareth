using Gareth.Domain.Players;

namespace Gareth.Application.Players;

public interface IPlayerTransferService
{
    Task<PlayerTransferFile> ExportAsync(long userId);

    Task<Player> ImportAsync(long targetUserId, PlayerTransferFile? file, long expectedTargetVersion);
}
