using System.Collections.Concurrent;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol;

public sealed class PlayerTurns
{
    private readonly ConcurrentDictionary<AccountNumber, SemaphoreSlim> _turns = new();

    public async Task<IDisposable> WaitAsync(AccountNumber number, CancellationToken cancellationToken)
    {
        var turn = _turns.GetOrAdd(number, _ => new SemaphoreSlim(1, 1));
        await turn.WaitAsync(cancellationToken);

        return new Turn(turn);
    }

    private sealed class Turn(SemaphoreSlim turn) : IDisposable
    {
        public void Dispose() => turn.Release();
    }
}
