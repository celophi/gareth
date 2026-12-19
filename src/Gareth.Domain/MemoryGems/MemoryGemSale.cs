using Gareth.Domain.Inventories;

namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemSale(IReadOnlyList<MemoryGemRecord> Sold, int Lucre, Balance LucreTotal);
