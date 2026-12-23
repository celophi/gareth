using Gareth.Api.Protocol;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Protocol;

public class PlayerTurnsTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private readonly PlayerTurns _turns = new();

    [Fact(DisplayName = "Player turns should make a player's second request wait until the first is done")]
    public async Task Test1()
    {
        Given("player 1's first request has its turn, and the second is waiting");
        var first = await _turns.WaitAsync(AccountNumber.From(1), TestContext.Current.CancellationToken);
        var second = _turns.WaitAsync(AccountNumber.From(1), TestContext.Current.CancellationToken);
        var waitedWhileFirstRan = !second.IsCompleted;

        When("the first request is done");
        first.Dispose();

        Then("I expect the second to have waited, and to get its turn now");
        waitedWhileFirstRan.Should().BeTrue();
        using var turn = await second.WaitAsync(Deadline, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Player turns should not make one player wait for another")]
    public async Task Test2()
    {
        Given("player 1 has a turn");
        using var first = await _turns.WaitAsync(AccountNumber.From(1), TestContext.Current.CancellationToken);

        When("player 2 asks for a turn");
        var other = _turns.WaitAsync(AccountNumber.From(2), TestContext.Current.CancellationToken);

        Then("I expect player 2 to get it at once");
        other.IsCompletedSuccessfully.Should().BeTrue();
        (await other).Dispose();
    }

    [Fact(DisplayName = "Player turns should stop waiting when the request is cancelled")]
    public async Task Test3()
    {
        Given("player 1 has a turn, and a second request that gives up");
        using var first = await _turns.WaitAsync(AccountNumber.From(1), TestContext.Current.CancellationToken);
        using var cancellation = new CancellationTokenSource();
        var second = _turns.WaitAsync(AccountNumber.From(1), cancellation.Token);

        When("the second request is cancelled");
        await cancellation.CancelAsync();

        Then("I expect it to stop waiting");
        await second.Invoking(task => task.WaitAsync(Deadline, TestContext.Current.CancellationToken))
            .Should().ThrowAsync<OperationCanceledException>();
    }
}
