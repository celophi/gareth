namespace Gareth.Api.Tests.Common;

public static class MockExtensions
{
    public static Mock<T> WithDefault<T, TReturn>(this Mock<T> mock, Func<TReturn> valueFunction, bool registerAsyncVersion = true)
        where T : class
    {
        if (mock.DefaultValueProvider is not BehavioralDefaultValueProvider provider)
        {
            provider = new BehavioralDefaultValueProvider(mock.DefaultValueProvider);
            mock.DefaultValueProvider = provider;
        }

        provider.RegisterDefault(valueFunction);

        if (registerAsyncVersion)
        {
            provider.RegisterDefault(() => Task.FromResult(valueFunction()));
        }

        return mock;
    }

    public static void ResetBehavioral(this Mock mock)
    {
        mock.Reset();

        if (mock.DefaultValueProvider is BehavioralDefaultValueProvider provider)
        {
            provider.ClearAllRegistrations();
        }
    }
}
