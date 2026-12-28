using Gareth.Application.Players;
using Gareth.Domain.Invites;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Invites;

internal class InviteService(
    IPlayerRepository playerRepository,
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IInviteService
{
    public async Task<InviteSummary> GetCodeAsync(UserId userId, long masterInviteId)
    {
        var invitees = await playerRepository.ListInviteesAsync(userId.AccountNumber);

        return await playerChanges.ApplyAsync(
            userId,
            player => player.ViewInvite(masterInviteId, invitees, masterDataProvider, timeProvider.GetUtcNow()),
            summary => summary.Granted.Gifts.Count > 0);
    }

    public async Task<GrantedRewards> RegisterAsync(UserId userId, string? inviteCode)
    {
        var inviter = InviteCodes.NumberOf(inviteCode);
        if (inviter is null || await playerRepository.GetByNumberAsync(inviter) is null)
        {
            throw new GameException(GameErrorType.InviteCodeNotFound, $"No player has the invite code {inviteCode}.");
        }

        return await playerChanges.ApplyAsync(
            userId, player => player.EnterInviteCode(inviter, masterDataProvider, timeProvider.GetUtcNow()));
    }
}
