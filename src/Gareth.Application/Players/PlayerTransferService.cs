using System.Security.Cryptography;
using System.Text.Json;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Players;

internal sealed class PlayerTransferService(
    IDeviceAccountRepository accounts,
    IPlayerRepository players,
    IPlayerChanges playerChanges,
    IPlayerFileProvider playerFiles) : IPlayerTransferService
{
    public async Task<PlayerTransferFile> ExportAsync(long userId)
    {
        var id = await RegisteredIdOfAsync(userId);
        var player = await players.GetByNumberAsync(id.AccountNumber) ?? throw NotFound(userId);
        using var document = JsonDocument.Parse(playerFiles.Write(player.WithoutServerTies()));
        var save = document.RootElement.Clone();

        return new PlayerTransferFile(PlayerTransferFile.CurrentFormatVersion, id.Value, player.Profile.Name, save, ChecksumOf(save));
    }

    public async Task<Player> ImportAsync(long targetUserId, PlayerTransferFile? file, long expectedTargetVersion)
    {
        var imported = PlayerOf(file);
        var id = await RegisteredIdOfAsync(targetUserId);

        return await playerChanges.ReplaceAsync(id, player => player.ReplacedBy(imported, expectedTargetVersion));
    }

    private Player PlayerOf(PlayerTransferFile? file)
    {
        if (file is not { FormatVersion: PlayerTransferFile.CurrentFormatVersion, Player.ValueKind: JsonValueKind.Object } ||
            UserId.From(file.SourceUserId) is not { } source)
        {
            throw Invalid($"Expected a Gareth player transfer file with format version {PlayerTransferFile.CurrentFormatVersion}.");
        }

        if (!string.Equals(file.Sha256, ChecksumOf(file.Player), StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid("The transfer file's player checksum does not match its contents.");
        }

        var player = playerFiles.Read(source.AccountNumber, file.Player.GetRawText());

        return string.Equals(player.Profile.Name, file.PlayerName, StringComparison.Ordinal)
            ? player
            : throw Invalid("The transfer file's player identity does not match its header.");
    }

    private async Task<UserId> RegisteredIdOfAsync(long userId) =>
        UserId.From(userId) is { } id && await accounts.GetByNumberAsync(id.AccountNumber) is not null ? id : throw NotFound(userId);

    private static GameException NotFound(long userId) => new(GameErrorType.PlayerNotFound, $"No player has user id {userId}.");

    private static GameException Invalid(string details) => new(GameErrorType.AccountTransferInvalid, details);

    private static string ChecksumOf(JsonElement save) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(save)));
}
