namespace Gareth.Tools.Tests.Common;

public static class AndroidSdk
{
    public static string? BuildTool(string name)
    {
        var roots = new[]
            {
                Environment.GetEnvironmentVariable("ANDROID_HOME"),
                Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Android", "Sdk"),
            }
            .OfType<string>()
            .Select(root => Path.Combine(root, "build-tools"))
            .Where(Directory.Exists);

        return roots
            .SelectMany(Directory.GetDirectories)
            .OrderByDescending(directory => Version.TryParse(Path.GetFileName(directory), out var version) ? version : new Version())
            .SelectMany(directory => new[] { Path.Combine(directory, name), Path.Combine(directory, name + ".bat"), Path.Combine(directory, name + ".exe") })
            .FirstOrDefault(File.Exists);
    }

    public static async Task<(int ExitCode, string Output)> RunAsync(string tool, params string[] arguments)
    {
        var start = new System.Diagnostics.ProcessStartInfo(tool)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = System.Diagnostics.Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        return (process.ExitCode, await output + await error);
    }
}
