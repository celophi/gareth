using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Invites;

public sealed record InviteRegisterResponseViewModel(int Code, RewardStructViewModel Reward);
