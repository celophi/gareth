# Behavioral test infrastructure

Ported from the `Common/` folder of
[Jose-A-ProfessorFrink/BehavioralTesting](https://github.com/Jose-A-ProfessorFrink/BehavioralTesting/tree/main/SimpleOrderingSystem.Tests/Common)
(see [ADR 0002](../../../docs/adr/0002-behavioral-testing.md)), updated for .NET 10, xUnit v3 and System.Text.Json.

- `WebApplicationFactoryFixture`: the class fixture each specification file uses to share one running API across its tests.
- `BehavioralTestContextFixture`: creates and reuses mocks, and resets them before each test.
- `ConfigurableWebApplicationFactory`: a `WebApplicationFactory` that registers mocks in place of the real services and removes background services.
- `MockExtensions.WithDefault`: makes a mock return a value for every call that returns that type.
- `ItShould.Be`: verifies a mock was called with an argument equivalent to the expected one.
- `HttpResponseMessageExtensions`: assertions on API responses, such as `ShouldBeCreatedWithResponseAsync` and `ShouldBeTheFollowingServiceExceptionBadRequestAsync`.
