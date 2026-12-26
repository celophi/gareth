using Gareth.Domain.Invites;
using Gareth.Domain.Players;

namespace Gareth.Application.Invites;

public interface IInviteService
{
    Task<InviteSummary> GetCodeAsync(UserId userId, long masterInviteId);

    Task<GrantedRewards> RegisterAsync(UserId userId, string? inviteCode);
}
