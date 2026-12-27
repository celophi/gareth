namespace Gareth.Tests.Screens;

public sealed record ScreenField(string Label, string Value, bool IsEnabled, bool IsSecret, IReadOnlyList<string> Choices);
