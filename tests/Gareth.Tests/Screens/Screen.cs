using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Gareth.Tests.Screens;

public sealed class Screen
{
    private static readonly HashSet<string> Headed = ["h1", "h2", "h3", "h4", "h5", "h6"];
    private static readonly HashSet<string> Fillable = ["input", "select", "textarea"];
    private static readonly HashSet<string> SectionTags = ["nav", "section"];
    private static readonly HashSet<string> SectionRoles = ["group", "region"];

    private readonly Func<IEnumerable<INode>> _page;
    private readonly Func<IEnumerable<INode>> _part;
    private readonly Action<string, InputFileContent> _attach;

    internal Screen(Func<IEnumerable<INode>> page, Action<string, InputFileContent> attach)
        : this(page, page, attach)
    {
    }

    private Screen(Func<IEnumerable<INode>> page, Func<IEnumerable<INode>> part, Action<string, InputFileContent> attach)
    {
        _page = page;
        _part = part;
        _attach = attach;
    }

    public static Screen Of(string html)
    {
        var document = new HtmlParser().ParseDocument(html);

        return new Screen(() => [document.DocumentElement], (_, _) => throw new NotSupportedException("A page read from its address can't be used, only read."));
    }

    public string Title => VisibleText.Of(Only(Elements.Where(element => element.LocalName == "title"), "title"));

    public string Text => string.Join(' ', _part().Select(VisibleText.Of).Where(text => text.Length > 0));

    public string? Alert => Message("alert");

    public string? Status => Message("status");

    public IReadOnlyList<string> Headings => [.. Elements.Where(element => Headed.Contains(element.LocalName)).Select(VisibleText.Of)];

    public IReadOnlyList<ScreenLink> Links => [.. Elements
        .Where(element => element.LocalName == "a" && element.HasAttribute("href"))
        .Select(link => new ScreenLink(NameOf(link), link.GetAttribute("href")!, link.GetAttribute("aria-current") == "page"))];

    public IReadOnlyList<string> Buttons => [.. ButtonElements.Select(NameOf)];

    public IReadOnlyList<string> EnabledButtons => [.. ButtonElements.Where(IsEnabled).Select(NameOf)];

    public IReadOnlyList<string> Pictures => [.. Elements.Where(element => element.GetAttribute("role") == "img").Select(NameOf)];

    public IReadOnlyList<string> ListItems => [.. Elements.Where(element => element.LocalName == "li").Select(VisibleText.Of)];

    public IReadOnlyList<(string Name, string Value)> Facts => [.. Elements
        .Where(element => element.LocalName == "dt")
        .Select(term => (VisibleText.Of(term), VisibleText.Of(term.NextElementSibling!)))];

    public IReadOnlyList<ScreenTable> Tables => [.. Elements.Where(element => element.LocalName == "table").Select(TableOf)];

    public ScreenTable Table => Only(Tables, "table");

    public ScreenLink Link(string name) => Only(Links.Where(link => link.Name == name), $"link '{name}'");

    public ScreenField Field(string label)
    {
        var field = FieldElement(label);
        IReadOnlyList<IElement> choices = [.. DescendantsOf(field).Where(element => element.LocalName == "option")];
        var value = field.GetAttribute("value") ?? string.Empty;
        if (choices.FirstOrDefault(choice => choice.GetAttribute("value") == value) is { } chosen)
        {
            value = VisibleText.Of(chosen);
        }

        return new ScreenField(label, value, IsEnabled(field), field.GetAttribute("type") == "password", [.. choices.Select(VisibleText.Of)]);
    }

    public Screen Section(string name) => Part(() => Only(Elements.Where(element => IsSection(element) && NameOf(element) == name), $"section '{name}'"));

    public Screen Row(string cell) => Part(() => Only(
        Elements.Where(element => element.LocalName == "tr" && CellsOf(element, "td").Select(VisibleText.Of).Contains(cell)), $"row with '{cell}'"));

    public Screen Follow(string linkName) => Part(() =>
    {
        var target = Link(linkName).Address.Split('#')[^1];

        return Only(AllOf(_page).Where(element => element.Id == target && element.HasAttribute("tabindex")), $"place to go to for the link '{linkName}'");
    });

    public void Type(string label, string text) => FillIn(label, text);

    public void Choose(string label, string choice)
    {
        var option = Only(
            DescendantsOf(FieldElement(label)).Where(element => element.LocalName == "option" && VisibleText.Of(element).StartsWith(choice, StringComparison.Ordinal)),
            $"choice '{choice}'");
        FillIn(label, option.GetAttribute("value")!);
    }

    public void Attach(string label, InputFileContent file) => _attach(Usable(FieldElement(label), label).Id!, file);

    public void Press(string button) => ButtonElement(button).Click();

    public Task PressAsync(string button) => ButtonElement(button).ClickAsync();

    private IEnumerable<IElement> Elements => AllOf(_part);

    private IEnumerable<IElement> ButtonElements => Elements.Where(element => element.LocalName == "button");

    private static IEnumerable<IElement> AllOf(Func<IEnumerable<INode>> nodes) => nodes().SelectMany(WithDescendantsOf).OfType<IElement>();

    private static IEnumerable<IElement> DescendantsOf(IElement element) => element.ChildNodes.SelectMany(WithDescendantsOf).OfType<IElement>();

    private static IEnumerable<INode> WithDescendantsOf(INode node) =>
        node is IElement element && VisibleText.IsHidden(element) ? [] : [node, .. node.ChildNodes.SelectMany(WithDescendantsOf)];

    private static bool IsSection(IElement element) => SectionTags.Contains(element.LocalName) || SectionRoles.Contains(element.GetAttribute("role") ?? string.Empty);

    private static bool IsEnabled(IElement element) => !element.HasAttribute("disabled");

    private static IElement Usable(IElement element, string name) =>
        IsEnabled(element) ? element : throw new InvalidOperationException($"'{name}' is disabled, so nobody can use it.");

    private static IEnumerable<IElement> CellsOf(IElement row, string tag) => row.Children.Where(cell => cell.LocalName == tag);

    private static ScreenTable TableOf(IElement table)
    {
        IReadOnlyList<IElement> parts = [.. DescendantsOf(table)];
        IReadOnlyList<IElement> rows = [.. parts.Where(element => element.LocalName == "tr")];

        return new ScreenTable(
            string.Join(' ', parts.Where(element => element.LocalName == "caption").Select(VisibleText.Of)),
            [.. rows.SelectMany(row => CellsOf(row, "th")).Where(header => header.GetAttribute("scope") == "col").Select(VisibleText.Of)],
            [.. rows.Select(row => CellsOf(row, "td").Select(VisibleText.Of).ToList()).Where(cells => cells.Count > 0)]);
    }

    private static T Only<T>(IEnumerable<T> found, string what)
    {
        IReadOnlyList<T> all = [.. found];

        return all.Count == 1 ? all[0] : throw new InvalidOperationException($"Expected one {what} on the screen, and found {all.Count}.");
    }

    private Screen Part(Func<IElement> part) => new(_page, () => [part()], _attach);

    private string? Message(string role)
    {
        IReadOnlyList<string> messages = [.. Elements.Where(element => element.GetAttribute("role") == role).Select(VisibleText.Of)];

        return messages.Count == 0 ? null : Only(messages, $"{role} message");
    }

    private string NameOf(IElement element)
    {
        if (element.GetAttribute("aria-labelledby") is { } labelId)
        {
            return VisibleText.Of(Only(AllOf(_page).Where(label => label.Id == labelId), $"label with id '{labelId}'"));
        }

        return element.GetAttribute("aria-label") ?? (IsSection(element) ? string.Empty : VisibleText.Of(element));
    }

    private IElement FieldElement(string label)
    {
        var labelled = Only(Elements.Where(element => element.LocalName == "label" && VisibleText.Of(element) == label), $"field labelled '{label}'");

        return Only(Elements.Where(element => Fillable.Contains(element.LocalName) && element.Id == labelled.GetAttribute("for")), $"field for the label '{label}'");
    }

    private IElement ButtonElement(string name) => Usable(Only(ButtonElements.Where(button => NameOf(button) == name), $"button '{name}'"), name);

    private void FillIn(string label, string value)
    {
        if (Usable(FieldElement(label), label).HasAttribute("blazor:oninput"))
        {
            FieldElement(label).Input(value);
        }

        if (FieldElement(label).HasAttribute("blazor:onchange"))
        {
            FieldElement(label).Change(value);
        }
    }
}
