using NetWasm.UI;

namespace BlaizioNw;

/// <summary>
/// Blaizio's declarative guards (ts/core.ts): document-level listeners that serve attributes on any
/// element, so a component only writes the attribute.
/// <list type="bullet">
/// <item><description><c>data-bz-prevent-keys="enter, mod+s"</c>: those combos' browser default is suppressed;</description></item>
/// <item><description><c>data-bz-autofocus</c>: focus the element (or the first control inside it) when it is rendered;</description></item>
/// <item><description><c>data-bz-autoselect</c>: select a field's text whenever it gains focus;</description></item>
/// <item><description><c>data-bz-key-click</c>: Enter and Space click an element that is a button in role only.</description></item>
/// </list>
/// </summary>
public static class BzGuards
{
    /// <summary>
    /// Makes sure the guards are installed once the calling component is in the document. Call while
    /// building, from a component that writes one of the attributes. Installing is idempotent.
    /// </summary>
    public static void Install()
    {
        var scripts = BzScripts.Current;
        Html.OnMount(() => scripts.Call("core", "installGuards", new BzArgs()));
    }
}
