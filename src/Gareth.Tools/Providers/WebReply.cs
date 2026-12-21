namespace Gareth.Tools.Providers;

public sealed record WebReply(int StatusCode, string Body)
{
    public bool Succeeded => StatusCode is >= 200 and < 300;
}
