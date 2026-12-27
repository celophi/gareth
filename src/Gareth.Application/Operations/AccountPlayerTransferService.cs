using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Operations;

internal sealed class AccountPlayerTransferService(IPlayerTransferRepository transfers, IDeviceAccountRepository accounts) : IAccountPlayerTransferService
{
    public const int CurrentFormatVersion = 1;
    public const int MaxPlayerJsonBytes = 20 * 1024 * 1024;

    public async Task<PlayerTransferData> ExportAsync(long userId)
    {
        var id = IdOf(userId);
        if (await accounts.GetByNumberAsync(id.AccountNumber) is null ||
            await transfers.ExportAsync(id.AccountNumber) is not { } snapshot)
        {
            throw NotFound(userId);
        }

        if (Encoding.UTF8.GetByteCount(snapshot.PlayerJson) > MaxPlayerJsonBytes)
        {
            throw Invalid("The player's save is too large for a transfer file.");
        }

        using var document = JsonDocument.Parse(snapshot.PlayerJson);
        var player = document.RootElement.Clone();
        return new PlayerTransferData(CurrentFormatVersion, id.Value, snapshot.Name, player, ChecksumOf(player));
    }

    public async Task<PlayerTransferImportResult> ImportAsync(long targetUserId, PlayerTransferData? package, long expectedTargetVersion)
    {
        var id = IdOf(targetUserId);
        if (expectedTargetVersion < 0 || package is null ||
            package.FormatVersion != CurrentFormatVersion || UserId.From(package.SourceUserId) is null ||
            package.Player.ValueKind != JsonValueKind.Object)
        {
            throw Invalid("Expected a Gareth player transfer file with format version 1 and a nonnegative target version.");
        }

        var playerJson = package.Player.GetRawText();
        if (Encoding.UTF8.GetByteCount(playerJson) > MaxPlayerJsonBytes)
        {
            throw Invalid("The player's save is too large for a transfer file.");
        }

        if (!string.Equals(package.Sha256, ChecksumOf(package.Player), StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid("The transfer file's player checksum does not match its contents.");
        }

        if (await accounts.GetByNumberAsync(id.AccountNumber) is null)
        {
            throw NotFound(targetUserId);
        }

        return await transfers.ImportAsync(id.AccountNumber, playerJson, package.PlayerName, expectedTargetVersion)
            ?? throw NotFound(targetUserId);
    }

    private static UserId IdOf(long userId) => UserId.From(userId) ?? throw NotFound(userId);

    private static GameException NotFound(long userId) => new(GameErrorType.PlayerNotFound, $"No player has user id {userId}.");

    private static GameException Invalid(string details) => new(GameErrorType.AccountTransferInvalid, details);

    private static string ChecksumOf(JsonElement player) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(player)));
}
