using System.ComponentModel;

namespace Gareth.Domain.SharedKernel;

public enum GameErrorType
{
    [Description("The device public key is missing. Initialize must send the device's RSA public key as the token.")]
    DevicePublicKeyMissing,

    [Description("The request does not name an account. The OAuth header must carry xoauth_requestor_id.")]
    RequestorMissing,

    [Description("No account matches the supplied identity.")]
    AccountNotFound,

    [Description("The supplied x_uid is invalid. It must be a decimal account id.")]
    XUidInvalid,

    [Description("The supplied player id is invalid. It must be a decimal user id.")]
    PlayerIdInvalid,

    [Description("No player has the supplied user id. A device enrolls its player with client/id first.")]
    PlayerNotFound,
}
