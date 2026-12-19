using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Gifts;

public sealed record GiftGetsResponseViewModel(int Code, IReadOnlyList<GiftStructViewModel> Gifts);
