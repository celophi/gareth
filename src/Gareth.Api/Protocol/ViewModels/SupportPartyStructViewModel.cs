using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record SupportPartyStructViewModel(IReadOnlyList<SupportPartySlotStructViewModel> Slots)
{
    private const int FirstAttribute = 1;
    private const int AttributeCount = 9;

    public static SupportPartyStructViewModel AvatarInEverySlot { get; } = new(
        [.. Enumerable.Range(FirstAttribute, AttributeCount).Select(attribute => new SupportPartySlotStructViewModel(attribute, StarterRoster.AvatarCharacterId, 0))]);
}
