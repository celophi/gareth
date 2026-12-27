using Gareth.Services;

namespace Gareth.Tests.Host;

public sealed class ImpatientTimeProvider : TimeProvider
{
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        base.CreateTimer(callback, state, dueTime == AnswerTimeLimitHandler.Limit ? TimeSpan.Zero : dueTime, period);
}
