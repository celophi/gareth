namespace Gareth.Tools.Providers;

public interface IWebProvider
{
    Task<bool> AnswersWithinAsync(string url, TimeSpan timeout, CancellationToken cancellationToken);
}
