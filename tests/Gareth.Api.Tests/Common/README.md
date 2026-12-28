# Behavioral test infrastructure

Ported from the `Common/` folder of
[Jose-A-ProfessorFrink/BehavioralTesting](https://github.com/Jose-A-ProfessorFrink/BehavioralTesting/tree/main/SimpleOrderingSystem.Tests/Common)
and updated for .NET 10, xUnit v3 and System.Text.Json. The original is MIT licensed: see [THIRD-PARTY-NOTICES.md](../../../THIRD-PARTY-NOTICES.md).

- `WebApplicationFactoryFixture`: the class fixture each specification file uses to share one running API across its tests.
- `BehavioralTestContext`: creates and reuses mocks, and resets them before each test. The fixtures hold one each, built with their own settings. Until a specification mocks them, the game database and the response signer are strict mocks that throw, so no test reaches a real one.
- `ConfigurableWebApplicationFactory`: a `WebApplicationFactory` that registers mocks in place of the real services and removes background services.
- `MockSourceExtensions.MockSignedRequests`: mocks the account lookup, the response signer and the clock that every signed request needs, and returns the three mocks.
- `PlayerStoreExtensions.MockPlayerStore`: mocks loading the player and saving it, with an optional callback that receives the saved player. Use it in place of setting up `GetPlayerByNumberAsync` and `UpdatePlayerAsync` by hand.
- `ItShould.Be`: verifies a mock was called with an argument equivalent to the expected one.
- `TestJson.Options`: how tests read every answer. A missing field, an unknown field or an unexpected null fails the test. Answers are read into the models in `TestModels/`, never the server's own ([BSP0031](../../../docs/coding-rules.md#bsp0031)).
- `GameJsonAssertions.ShouldContainNoNullsAsync`: checks that nothing in an answer is null, for answers the game reads without checking.
- `HttpResponseMessageExtensions`: assertions on API responses, such as `ShouldBeCreatedWithResponseAsync` and `ShouldBeTheFollowingServiceExceptionBadRequestAsync`.
