namespace Gareth.Api.Tests.Common;

public static class ConfigurableWebApplicationFactoryExtensions
{
    public static Mock<T> Mock<T>(this IConfigurableWebApplicationFactory factory, MockBehavior behavior = MockBehavior.Default)
        where T : class
    {
        var mock = new Mock<T>(behavior) { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

        factory.ConfigureTestServices(services => services.ReplaceAllWithSingleton(mock.Object));

        return mock;
    }
}
