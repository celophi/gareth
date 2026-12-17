using System.Text.Json.Serialization;

namespace Gareth.Api.Users;

public sealed record ClientIdRequestViewModel([property: JsonPropertyName("x_uid")] string? XUid, string? Hdr);
