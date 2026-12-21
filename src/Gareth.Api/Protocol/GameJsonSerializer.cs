using System.Text.Json;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class GameJsonSerializer(GameCalendar calendar)
{
    private readonly JsonSerializerOptions options = GameJson.For(calendar);

    public GameCalendar Calendar => calendar;

    public byte[] Serialize(object payload) => JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType(), options);

    public T? Deserialize<T>(byte[] json) => JsonSerializer.Deserialize<T>(json, options);
}
