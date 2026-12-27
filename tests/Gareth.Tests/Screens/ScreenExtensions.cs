using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Gareth.Tests.Screens;

public static class ScreenExtensions
{
    public static Screen Show<TPage>(this BunitContext context, Action<ComponentParameterCollectionBuilder<TPage>>? parameters = null)
        where TPage : class, IComponent
    {
        var page = context.Render(parameters);

        return new Screen(
            () => page.Nodes,
            (fieldId, file) => page.FindComponents<InputFile>()
                .Single(input => Equals(input.Instance.AdditionalAttributes?["id"], fieldId))
                .UploadFiles(file));
    }
}
