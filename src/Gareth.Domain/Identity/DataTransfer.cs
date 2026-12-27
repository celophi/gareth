using System.Security.Cryptography;
using System.Text;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed record DataTransfer
{
    public const int CodeLength = 12;
    public const int MaxFailedTries = 5;
    public static readonly TimeSpan VerificationLifetime = TimeSpan.FromMinutes(30);

    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int HashIterations = 100_000;
    private const int HashLength = 32;
    private const char HashSeparator = ':';

    private DataTransfer(AccountNumber number, string code, DateTimeOffset issuedAt)
    {
        Number = number;
        Code = code;
        IssuedAt = issuedAt;
    }

    public AccountNumber Number { get; }

    public string Code { get; }

    public DateTimeOffset IssuedAt { get; }

    public string? PasswordHash { get; private init; }

    public int FailedTries { get; private init; }

    public DataTransferVerification? Verification { get; private init; }

    public long Version { get; private init; }

    public bool IsLocked => FailedTries >= MaxFailedTries;

    public static DataTransfer Issue(AccountNumber number, Guid seed, DateTimeOffset issuedAt) =>
        new(number, CodeOf(seed), issuedAt);

    public static DataTransfer Reconstitute(
        AccountNumber number,
        string code,
        DateTimeOffset issuedAt,
        string? passwordHash,
        int failedTries,
        DataTransferVerification? verification,
        long version) =>
        new(number, code, issuedAt)
        {
            PasswordHash = passwordHash,
            FailedTries = failedTries,
            Verification = verification,
            Version = version,
        };

    public static string NormalizedCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    public DataTransfer Reissued(Guid seed, DateTimeOffset issuedAt) =>
        new(Number, CodeOf(seed), issuedAt) { Version = Version };

    public DataTransfer WithPassword(string? password, Guid salt) =>
        string.IsNullOrEmpty(password)
            ? throw new GameException(GameErrorType.TransferPasswordInvalid)
            : this with { PasswordHash = HashOf(password, salt.ToByteArray()), FailedTries = 0, Verification = null };

    public DataTransferAttempt Verify(string? password, DataTransferVerification verification)
    {
        if (PasswordHash is null)
        {
            throw new GameException(GameErrorType.TransferPasswordMissing);
        }

        if (IsLocked)
        {
            throw new GameException(GameErrorType.TransferLocked);
        }

        return Matches(password ?? string.Empty)
            ? new DataTransferAttempt(this with { FailedTries = 0, Verification = verification }, true)
            : new DataTransferAttempt(this with { FailedTries = FailedTries + 1, Verification = null }, false);
    }

    public bool IsVerifiedAt(DateTimeOffset now) =>
        Verification is { } verification && now - verification.VerifiedAt <= VerificationLifetime;

    public DataTransferVerification Completing(string? token, string? uuid, DateTimeOffset now)
    {
        if (Verification is not { } verification || verification.Token != token || verification.Uuid.Value != uuid?.Trim())
        {
            throw new GameException(GameErrorType.TransferTokenInvalid);
        }

        return IsVerifiedAt(now) ? verification : throw new GameException(GameErrorType.TransferExpired);
    }

    private static string CodeOf(Guid seed) =>
        string.Concat(seed.ToByteArray().Take(CodeLength).Select(value => CodeAlphabet[value % CodeAlphabet.Length]));

    private static string HashOf(string password, byte[] salt) =>
        Convert.ToBase64String(salt) + HashSeparator + Convert.ToBase64String(DerivedKeyOf(password, salt));

    private static byte[] DerivedKeyOf(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, HashIterations, HashAlgorithmName.SHA256, HashLength);

    private bool Matches(string password)
    {
        var parts = PasswordHash!.Split(HashSeparator);

        return CryptographicOperations.FixedTimeEquals(
            DerivedKeyOf(password, Convert.FromBase64String(parts[0])),
            Convert.FromBase64String(parts[1]));
    }
}
