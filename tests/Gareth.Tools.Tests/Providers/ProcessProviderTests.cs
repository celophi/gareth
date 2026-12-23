using System.Globalization;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Providers;

public sealed class ProcessProviderTests
{
    private readonly ProcessProvider _provider = new();

    [Fact(DisplayName = "Process provider should return what a program writes, show it live and report success")]
    public async Task Test1()
    {
        Given("somewhere to show the output");
        using var live = new StringWriter();

        When("I ask .NET for its version");
        var result = await _provider.RunAsync("dotnet", ["--version"], live, TestContext.Current.CancellationToken);

        Then("I expect the version, both returned and shown");
        result.Succeeded.Should().BeTrue();
        result.Output.Trim().Should().MatchRegex(@"^\d+\.");
        live.ToString().Should().Be(result.Output);
    }

    [Fact(DisplayName = "Process provider should report failure when the program fails")]
    public async Task Test2()
    {
        When("I run .NET with a command it does not have");
        var result = await _provider.RunAsync("dotnet", ["no-such-command-here"], null, TestContext.Current.CancellationToken);

        Then("I expect a failure with its message");
        result.Succeeded.Should().BeFalse();
        result.Output.Should().NotBeEmpty();
    }

    [Fact(DisplayName = "Process provider should name the program when it is not installed")]
    public async Task Test3()
    {
        When("I run a program that does not exist");
        var run = () => _provider.RunAsync("gareth-no-such-program", [], null, TestContext.Current.CancellationToken);

        Then("I expect an error that names it");
        (await run.Should().ThrowAsync<ProgramNotFoundException>()).Which.Program.Should().Be("gareth-no-such-program");
    }

    [Fact(DisplayName = "Process provider should stream what a program writes, and return its errors apart")]
    public async Task Test4()
    {
        Given("somewhere to keep the output");
        using var received = new MemoryStream();

        When("I stream .NET's version");
        var result = await _provider.StreamAsync("dotnet", ["--version"], (stream, token) => stream.CopyToAsync(received, token), TestContext.Current.CancellationToken);

        Then("I expect the version in the stream, and no errors");
        result.Should().Be(new ProcessResult(0, string.Empty));
        System.Text.Encoding.UTF8.GetString(received.ToArray()).Should().MatchRegex(@"^\d+\.");
    }

    [Fact(DisplayName = "Process provider should stop the program when reading its output fails")]
    public async Task Test5()
    {
        Given("a reader that fails at once");
        static Task FailAsync(Stream stream, CancellationToken token) => throw new IOException("The disk is full.");

        When("I stream a program's output to it");
        var run = () => _provider.StreamAsync("dotnet", ["--info"], FailAsync, TestContext.Current.CancellationToken);

        Then("I expect the reader's error");
        await run.Should().ThrowAsync<IOException>().WithMessage("The disk is full.");
    }

    [Fact(DisplayName = "Process provider should stop the program when its run is cancelled")]
    public async Task Test6()
    {
        Given("a program that prints its process id, then waits half a minute, and a run cancelled once the id is printed");
        var (program, arguments) = OperatingSystem.IsWindows()
            ? ("powershell", new[] { "-NoProfile", "-Command", "$PID; Start-Sleep -Seconds 30" })
            : ("sh", new[] { "-c", "echo $$; exec sleep 30" });
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var output = new FirstLineWriter();
        _ = output.FirstLine.ContinueWith(_ => cancellation.Cancel(), TaskScheduler.Default);

        When("I run it");
        var run = () => _provider.RunAsync(program, arguments, output, cancellation.Token);

        Then("I expect the run cancelled, and that very program no longer running");
        await run.Should().ThrowAsync<OperationCanceledException>();
        IsRunning(int.Parse(await output.FirstLine, CultureInfo.InvariantCulture)).Should().BeFalse();
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private sealed class FirstLineWriter : StringWriter
    {
        private readonly TaskCompletionSource<string> _firstLine = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<string> FirstLine => _firstLine.Task;

        public override void WriteLine(string? value)
        {
            base.WriteLine(value);
            _firstLine.TrySetResult(value?.Trim() ?? string.Empty);
        }
    }
}
