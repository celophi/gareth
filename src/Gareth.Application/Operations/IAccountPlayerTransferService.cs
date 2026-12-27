using Gareth.Domain.Players;

namespace Gareth.Application.Operations;

public interface IAccountPlayerTransferService
{
    Task<PlayerTransferData> ExportAsync(long userId);

    Task<PlayerTransferImportResult> ImportAsync(long targetUserId, PlayerTransferData? package, long expectedTargetVersion);
}
