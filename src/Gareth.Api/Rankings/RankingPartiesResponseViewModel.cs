using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Rankings;

public sealed record RankingPartiesResponseViewModel(int Code, IReadOnlyList<RankingPartyStructViewModel> RankingParties);
