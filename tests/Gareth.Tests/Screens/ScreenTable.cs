namespace Gareth.Tests.Screens;

public sealed record ScreenTable(string Caption, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);
