using System.Text;
using AngleSharp.Dom;

namespace Gareth.Tests.Screens;

internal static class VisibleText
{
    private static readonly HashSet<string> Inline = ["a", "code", "em", "span", "strong", "time"];
    private static readonly HashSet<string> NotRead = ["input", "script", "select", "style", "svg", "textarea"];

    public static string Of(INode node)
    {
        var text = new StringBuilder();
        Append(node, text);

        return string.Join(' ', text.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool IsHidden(IElement element) => element.HasAttribute("hidden") || element.GetAttribute("aria-hidden") == "true";

    private static void Append(INode node, StringBuilder text)
    {
        if (node is IText words)
        {
            text.Append(words.Data);
            return;
        }

        if (node is not IElement element)
        {
            return;
        }

        if (NotRead.Contains(element.LocalName) || IsHidden(element))
        {
            return;
        }

        var space = Inline.Contains(element.LocalName) ? string.Empty : " ";
        text.Append(space);
        foreach (var child in element.ChildNodes)
        {
            Append(child, text);
        }

        text.Append(space);
    }
}
