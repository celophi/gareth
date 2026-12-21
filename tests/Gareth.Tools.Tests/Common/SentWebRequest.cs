namespace Gareth.Tools.Tests.Common;

public sealed record SentWebRequest(HttpMethod Method, string Url, IReadOnlyDictionary<string, string> Headers, string? Json);
