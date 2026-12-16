using FluentAssertions.Equivalency;

namespace Gareth.Api.Tests.Common;

public static class ItShould
{
    public static T Be<T>(T expected) =>
        It.Is<T>(actual => AssertEquivalence(actual, expected, options => options));

    public static T Be<T>(T expected, Func<EquivalencyAssertionOptions<T>, EquivalencyAssertionOptions<T>> config) =>
        It.Is<T>(actual => AssertEquivalence(actual, expected, config));

    private static bool AssertEquivalence<T>(
        T actual,
        T expected,
        Func<EquivalencyAssertionOptions<T>, EquivalencyAssertionOptions<T>> config)
    {
        actual.Should().BeEquivalentTo(expected, config);
        return true;
    }
}
