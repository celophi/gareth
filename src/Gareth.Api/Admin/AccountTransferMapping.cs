using Gareth.Application.Operations;
using Gareth.Domain.Players;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AccountTransferMapping
{
    public static PlayerTransferData? ToData(this AccountPlayerImportRequest request) =>
        request.Package is { } package
            ? new PlayerTransferData(package.FormatVersion, package.SourceUserId, package.PlayerName, package.Player, package.Sha256)
            : null;

    public static PlayerTransferPackage ToPackage(this PlayerTransferData data) =>
        new(data.FormatVersion, data.SourceUserId, data.PlayerName, data.Player) { Sha256 = data.Sha256 };

    public static AccountPlayerImportSummary ToSummary(this PlayerTransferImportResult result, long userId) =>
        new(userId, result.Name, result.Version);
}
