using System.Text.Json.Serialization;

namespace Gareth.Api.Protocol;

[JsonConverter(typeof(GameTimeJsonConverter))]
public readonly record struct GameTime(DateTimeOffset? Actual)
{
    public static GameTime None { get; }

    public static GameTime Of(DateTimeOffset? actual) => new(actual);
}
