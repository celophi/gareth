namespace Gareth.Api.Tests.Common;

public interface IMockSource
{
    Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class;
}
