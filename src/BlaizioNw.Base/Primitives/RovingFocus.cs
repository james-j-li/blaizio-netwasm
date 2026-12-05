using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// The roving-tabindex keyboard pattern of composite widgets (radio groups, toggle groups, toolbars,
/// tabs): the port of upstream's <c>BaseRovingFocusGroup</c>, as a call rather than a wrapper
/// element. Items mark themselves with <c>data-bz-roving-item</c> (and the selected one with
/// <c>data-roving-active</c>, which seeds the tab stop); arrow keys move focus between them and only
/// one is in the tab sequence. ts/rovingFocus.ts owns the items' <c>tabindex</c>, so a component
/// never renders one on an item.
/// </summary>
public static class RovingFocus
{
    /// <summary>
    /// Makes <paramref name="container"/> a roving-focus group. Call while building the component
    /// that owns the container: the script attaches once it is in the document and detaches with the
    /// component.
    /// </summary>
    /// <param name="selectOnFocus">Click an item as arrow navigation focuses it (the ARIA radio pattern).</param>
    public static void Attach(Element container, Orientation orientation, bool loop, bool selectOnFocus = false)
    {
        var scripts = BzScripts.Current;
        // The script reads the live direction from the DOM; this is only its fallback while detached.
        var dir = BaseDirectionProvider.Current ?? Direction.Ltr;
        IBzScriptHandle? handle = null;
        Html.OnMount(() => handle = scripts.Create("rovingFocus", "createRovingFocus", new BzArgs()
            .Element(container)
            .Object(o => o
                .Name("orientation").String(orientation.ToAttribute())
                .Name("dir").String(dir.ToAttribute())
                .Name("loop").Bool(loop)
                .Name("selectOnFocus").Bool(selectOnFocus))));
        Html.OnCleanup(() => handle?.Dispose());
    }
}
