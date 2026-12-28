using System.Text.Json.Serialization;

namespace Gareth.Shared;

[JsonConverter(typeof(JsonStringEnumConverter<GiftKind>))]
public enum GiftKind
{
    SpiritCrystals,
    Lucre,
    Item,
    Ally,
    MemoryGem,
}
