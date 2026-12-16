using System.Text.Json.Serialization;

namespace Gareth.Api.Users;

public record ClientIdRequestViewModel([property: JsonPropertyName("x_uid")] string? XUid, string? Hdr);
