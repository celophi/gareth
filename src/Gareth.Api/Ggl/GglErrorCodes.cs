using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Ggl;

public static class GglErrorCodes
{
    public const string MigrationPath = "/v1.0/migration";

    public const int PasswordInvalid = 6001;
    public const int CodeNotIssued = 6002;
    public const int CodeNotFound = 7002;
    public const int PasswordMissing = 7003;
    public const int PasswordWrong = 7004;
    public const int CodeLocked = 7005;
    public const int MigrationFailed = 8001;
    public const int TokenInvalid = 8002;
    public const int TokenExpired = 8003;

    public static int CodeOf(GameErrorType errorType) => errorType switch
    {
        GameErrorType.TransferPasswordInvalid => PasswordInvalid,
        GameErrorType.TransferCodeNotIssued => CodeNotIssued,
        GameErrorType.TransferCodeNotFound => CodeNotFound,
        GameErrorType.TransferPasswordMissing => PasswordMissing,
        GameErrorType.TransferPasswordWrong => PasswordWrong,
        GameErrorType.TransferLocked => CodeLocked,
        GameErrorType.TransferTokenInvalid => TokenInvalid,
        GameErrorType.TransferExpired => TokenExpired,
        _ => MigrationFailed,
    };
}
