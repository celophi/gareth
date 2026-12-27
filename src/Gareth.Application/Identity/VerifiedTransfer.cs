using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Identity;

public sealed record VerifiedTransfer(AccountNumber Number, DataTransferVerification Verification, int Gems);
