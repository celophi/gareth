using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AccountTransferMapping
{
    public static PlayerTransferFile? ToFile(this AccountPlayerImportRequest request) =>
        request.Package is { } package
            ? new PlayerTransferFile(package.FormatVersion, package.SourceUserId, package.PlayerName, package.Player, package.Sha256)
            : null;

    public static PlayerTransferPackage ToPackage(this PlayerTransferFile file) =>
        new(file.FormatVersion, file.SourceUserId, file.PlayerName, file.Player) { Sha256 = file.Sha256 };

    public static AccountPlayerImportSummary ToImportSummary(this Player player) =>
        new(player.UserId.Value, string.IsNullOrWhiteSpace(player.Profile.Name) ? null : player.Profile.Name);
}
