using System.Text.Json;
using System.Text.Json.Serialization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class GameTimeJsonConverter(GameCalendar calendar) : JsonConverter<GameTime>
{
    public GameTimeJsonConverter()
        : this(GameCalendar.Today)
    {
    }

    public override GameTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var seconds = reader.GetInt64();
        return seconds == 0 ? GameTime.None : GameTime.Of(calendar.ActualAt(DateTimeOffset.FromUnixTimeSeconds(seconds)));
    }

    public override void Write(Utf8JsonWriter writer, GameTime value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(SecondsOf(value));

    private long SecondsOf(GameTime value) => value.Actual switch
    {
        null => 0,
        { } actual when actual <= DateTimeOffset.UnixEpoch => actual.ToUnixTimeSeconds(),
        { } actual => calendar.ShownAt(actual).ToUnixTimeSeconds(),
    };
}
