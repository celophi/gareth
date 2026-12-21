using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public static class GameJson
{
    public static JsonSerializerOptions Options { get; } = For(GameCalendar.Today);

    public static JsonSerializerOptions For(GameCalendar calendar)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            Converters = { new GameTimeJsonConverter(calendar) },
        };
        options.MakeReadOnly();
        return options;
    }
}
