using Xunit;

namespace Gareth.Testing;

public static class Steps
{
    public static void Given(string description) => Write("Given", description);

    public static void When(string description) => Write("When", description);

    public static void Then(string description) => Write("Then", description);

    private static void Write(string keyword, string description) =>
        TestContext.Current.TestOutputHelper?.WriteLine($"{keyword} {description}");
}
