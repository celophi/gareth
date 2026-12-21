namespace Gareth.Domain.Rankings;

public sealed record RankingSlot(
    RankingUnit MainCharacter,
    RankingUnit MainMemoryGem,
    RankingUnit SubCharacter,
    RankingUnit SubMemoryGem);
