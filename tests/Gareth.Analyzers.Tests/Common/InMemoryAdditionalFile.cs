using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Gareth.Analyzers.Tests.Common;

public sealed class InMemoryAdditionalFile(string path, string text) : AdditionalText
{
    public override string Path => path;

    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
}
