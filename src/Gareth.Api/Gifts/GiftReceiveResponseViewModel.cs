using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Gifts;

public sealed record GiftReceiveResponseViewModel(int Code, IReadOnlyList<GiftStructViewModel> Gifts, RewardStructViewModel Reward);
