using System.Collections.Concurrent;
using System.Text.Json;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class GameJsonSerializer
{
    private readonly ConcurrentDictionary<GameCalendar, JsonSerializerOptions> options = new();

    public byte[] Serialize(object payload, GameCalendar calendar) =>
        JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType(), OptionsFor(calendar));

    public T? Deserialize<T>(byte[] json, GameCalendar calendar) => JsonSerializer.Deserialize<T>(json, OptionsFor(calendar));

    private JsonSerializerOptions OptionsFor(GameCalendar calendar) => options.GetOrAdd(calendar, GameJson.For);
}
