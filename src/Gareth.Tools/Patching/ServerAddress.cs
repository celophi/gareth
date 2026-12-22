namespace Gareth.Tools.Patching;

public sealed record ServerAddress
{
    public const int MaximumLength = 34;

    private const string HttpsPrefix = "https://";

    private ServerAddress(string baseUrl) => BaseUrl = baseUrl;

    public string BaseUrl { get; }

    public bool IsThePhoneItself => new Uri(BaseUrl).IsLoopback;

    public bool IsHttps => new Uri(BaseUrl).Scheme == Uri.UriSchemeHttps;

    public static ServerAddress Parse(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new OperatorException($"The server address '{value}' must be an http:// or https:// address, such as http://203.0.113.7:8899.");
        }

        if (uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0)
        {
            throw new OperatorException($"The server address '{value}' must be only a scheme, a host and a port, with no path.");
        }

        var baseUrl = uri.GetLeftPart(UriPartial.Authority);
        if (baseUrl.Length > MaximumLength)
        {
            throw new OperatorException(
                $"The server address '{baseUrl}' is {baseUrl.Length} characters. It must fit in the shortest address it replaces: {MaximumLength} characters."
                + (uri.Scheme == Uri.UriSchemeHttps ? $" With https:// and no port, that leaves {MaximumLength - HttpsPrefix.Length} for the host name." : string.Empty));
        }

        return new ServerAddress(baseUrl);
    }
}
