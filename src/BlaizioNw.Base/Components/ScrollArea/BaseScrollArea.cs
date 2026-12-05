// Port of Blaizio's BaseScrollArea and ScrollAreaType. The engine (ts/scrollArea.ts) is pure DOM:
// it finds the viewport, scrollbars and thumbs by their data-slot hooks and never calls back.
// Left out: nothing beyond the Blazor circuit handling.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>When a <see cref="BaseScrollArea"/>'s overlay scrollbars are shown.</summary>
public enum ScrollAreaType
{
    /// <summary>Whenever the content overflows that axis (the default).</summary>
    Auto,

    /// <summary>Always while the content overflows; never auto-hidden.</summary>
    Always,

    /// <summary>Only while scrolling, fading out shortly after.</summary>
    Scroll,

    /// <summary>While the pointer is over the area or while scrolling.</summary>
    Hover,
}

/// <summary>
/// Headless scroll area root: a <c>&lt;div data-slot="scroll-area"&gt;</c> that wires the overlay
/// scrollbar engine onto its subtree once mounted. The styled layer supplies the viewport
/// (<c>data-slot="scroll-area-viewport"</c>), the measured content (<c>data-scroll-area-content</c>),
/// scrollbars (<c>data-slot="scroll-area-scrollbar"</c> with <c>data-orientation</c>) and thumbs.
/// </summary>
public sealed class BaseScrollArea : Component
{
    public ScrollAreaType Behavior { get; set; } = ScrollAreaType.Auto;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var scripts = BzScripts.Current;
        BzScripts.Preload(["scrollArea"]);
        var root = Div(
            Attr("data-slot", "scroll-area"),
            Attr("data-type", Behavior switch
            {
                ScrollAreaType.Always => "always",
                ScrollAreaType.Scroll => "scroll",
                ScrollAreaType.Hover => "hover",
                _ => "auto",
            }),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("scrollArea", "createScrollArea", new BzArgs().Element(root)));
        OnCleanup(() => handle?.Dispose());
        return root;
    }
}
