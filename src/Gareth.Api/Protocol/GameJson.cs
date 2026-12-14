using System.Text.Json;

namespace Gareth.Api.Protocol;

public static class GameJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
