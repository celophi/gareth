using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Shops;

public sealed record ShopExchangeResponseViewModel(int Code, RewardStructViewModel Reward, ExchangeStructViewModel Exchange);
