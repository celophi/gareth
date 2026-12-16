using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public sealed class StubWebProvider(Func<string, bool> answers) : IWebProvider
{
    public Task<bool> AnswersWithinAsync(string url, TimeSpan timeout, CancellationToken cancellationToken) => Task.FromResult(answers(url));
}
