using NetWasm.UI;

namespace Gallery.Sections;

/// <summary>Every section of the gallery, in page order. One line per ported family.</summary>
internal static class All
{
    public static readonly (string Title, Func<Node> Build)[] Sections =
    [
        (ButtonSection.Title, ButtonSection.Build),
        (DialogSection.Title, DialogSection.Build),
    ];
}
