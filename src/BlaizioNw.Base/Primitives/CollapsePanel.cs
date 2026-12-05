using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// An expandable panel that animates its height: the port of upstream's <c>CollapsiblePanelBase</c>,
/// shared by <see cref="BaseCollapsibleContent"/> and <see cref="BaseAccordionContent"/>.
/// ts/collapse.ts measures the panel's natural height into <c>--bz-collapsible-content-height</c> /
/// <c>--bz-accordion-content-height</c> (the heights the styles' keyframes animate to) and keeps it
/// fresh while the panel is open.
/// </summary>
/// <remarks>
/// The removal half of upstream's handshake is NetWasm.UI's: a panel that leaves is a
/// <c>When(...).AnimateExit()</c> branch, kept with <c>data-state="closed"</c> until its exit
/// animation ends. A panel kept rendered while closed (<c>hidden="until-found"</c>, so find-in-page
/// reaches it) never leaves, so there the script reports the end of the exit animation
/// (<c>OnCloseFinished</c>) and the panel hides itself then.
/// </remarks>
public static class CollapsePanel
{
    /// <summary>
    /// Renders the panel. Call while building. <paramref name="attributes"/> go on the panel element
    /// (its id, role, the caller's attributes); the panel adds <c>data-state</c> and, when kept
    /// rendered, <c>hidden</c>.
    /// </summary>
    /// <param name="open">Whether the panel is open (tracked).</param>
    /// <param name="keepRendered">Keep the closed panel in the page, hidden, instead of removing it.</param>
    /// <param name="onBeforeMatch">Find-in-page matched text in a kept, closed panel: open it.</param>
    public static Content Render(Func<bool> open, bool keepRendered, Content[] attributes, Slot? child, Action? onBeforeMatch = null)
    {
        var scripts = BzScripts.Current;
        if (!keepRendered)
        {
            return When(open, () =>
            {
                var panel = Div(Attr("data-state", "open"), Spread(attributes), child is null ? Spread() : child);
                Attach(scripts, panel, null, null);
                return panel;
            }).AnimateExit();
        }

        var hidden = new Signal<bool>(!open());
        Element el = Div(
            Attr("data-state", () => open() ? "open" : "closed"),
            Attr("hidden", () => hidden.Value ? "until-found" : null),
            Spread(attributes),
            child is null ? Spread() : child);
        var handle = Attach(
            scripts,
            el,
            onCloseFinished: () =>
            {
                if (!open())
                {
                    hidden.Value = true;
                }
            },
            onBeforeMatch: onBeforeMatch);
        var first = true;
        _ = new Effect(() =>
        {
            var isOpen = open();
            if (first)
            {
                first = false;
                return;
            }

            if (isOpen)
            {
                hidden.Value = false;
                OnMount(() => handle.Value?.Invoke("measure"));
            }
            else
            {
                // Once the closed state is on the page: the script waits for the exit animation (or
                // reports at once when the style has none).
                OnMount(() => handle.Value?.Invoke("onClosing"));
            }
        });
        return el;
    }

    private static StrongBox Attach(IBzScripts scripts, Element panel, Action? onCloseFinished, Action? onBeforeMatch)
    {
        var box = new StrongBox();
        OnMount(() => box.Value = scripts.Create("collapse", "createCollapse", new BzArgs()
            .Element(panel)
            .Ref(new BzCallbacks((method, _) =>
            {
                if (method == "OnCloseFinished")
                {
                    onCloseFinished?.Invoke();
                }
                else if (method == "OnBeforeMatch")
                {
                    onBeforeMatch?.Invoke();
                }
            }))));
        OnCleanup(() => box.Value?.Dispose());
        return box;
    }

    private sealed class StrongBox
    {
        public IBzScriptHandle? Value;
    }
}
