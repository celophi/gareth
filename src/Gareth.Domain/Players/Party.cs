namespace Gareth.Domain.Players;

public sealed record Party(
    int PartyId,
    IReadOnlyList<PartySlot> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    long Score)
{
    public IEnumerable<string> CharacterIds() => Slots
        .SelectMany(slot => new[] { slot.MainCharacterId, slot.SubCharacterId })
        .Where(id => !string.IsNullOrEmpty(id));

    public IEnumerable<string> MainCharacterIds() => Slots
        .Select(slot => slot.MainCharacterId)
        .Where(id => !string.IsNullOrEmpty(id));
}
