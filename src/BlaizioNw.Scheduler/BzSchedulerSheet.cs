using BlaizioNw.Ui;
using NetWasm.UI;
#if NETWASM
using NetWasm.UI.Browser;
#endif
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// When the chrome's surfaces open as bottom sheets: one breakpoint for all of them. A phone held upright
/// (under 640 px wide), or a touch screen too short for a popover (a phone on its side).
/// </summary>
public static class SchedulerSurface
{
    /// <summary>The media query (CSS has the same one in bz-scheduler.css).</summary>
    public const string SheetQuery = "(max-width: 639.98px), (pointer: coarse) and (max-height: 520px)";

    /// <summary>Whether a surface that opens now opens as a sheet (false without a browser).</summary>
    public static bool UseSheet() => BrowserReadings.MatchMedia?.Invoke(SheetQuery) ?? false;
}

/// <summary>
/// A bottom sheet for the scheduler chrome on a phone (a <see cref="BzDrawer"/> from the bottom edge): a drag
/// handle, the title, and a body that scrolls while a footer of the body's own (<c>.bz-scheduler-editor-footer</c>,
/// or <c>.bz-scheduler-sheet-footer</c>) stays in view at its foot, above the home indicator. It closes by a
/// swipe down, a tap on the backdrop, Escape and the Back gesture; the focus stays inside while it is open; it
/// sits above the on-screen keyboard (visualViewport) instead of jumping when the keyboard opens.
/// </summary>
/// <remarks>
/// The event editor, the link editor, the level options, View, the conflict dialog, the context menu, the row
/// menu and the toolbar's More all use it below <see cref="SchedulerSurface.SheetQuery"/>.
/// </remarks>
public sealed class BzSchedulerSheet : Component
{
    /// <summary>Whether it is open; the sheet sets it to false when it is dismissed.</summary>
    public Signal<bool> Open { get; set; } = null!;

    /// <summary>Called when it opens or is dismissed (a swipe, the backdrop, Escape, Back).</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>The title, at the top under the handle.</summary>
    public Slot? Title { get; set; }

    /// <summary>A line under the title.</summary>
    public string? Description { get; set; }

    /// <summary>The sheet's <c>data-scheduler</c> value (for a page's own styles and the browser checks).</summary>
    public string? Part { get; set; }

    /// <summary>The body: it scrolls; a footer in it stays in view.</summary>
    public Slot? ChildContent { get; set; }

    /// <summary>
    /// The timeline it belongs to, when known: the sheet reads in its language and mirrors with it (right to left), and its
    /// close button is named in that language.
    /// </summary>
    public Scheduling.Timeline.TimelineModel? Model { get; set; }

    protected override Node Build()
    {
        var open = Open;
        var change = OnOpenChange;
        var title = Title;
        var description = Description;
        var part = Part;
        var body = ChildContent;
        var attributes = Attributes;
        var model = Model;
        return new BzDrawer
        {
            Open = open,
            OnOpenChange = change,
            ChildContent = new Slot(() => new BzDrawerContent
            {
                Side = PanelSide.Bottom,
                ShowHandle = true,
                // Its own close button, first in the sheet: the focus lands there when it opens (not on a field,
                // which would raise the keyboard over half of it).
                ShowCloseButton = false,
                Attributes =
                [
                    Class("bz-scheduler-sheet"),
                    Attr("data-scheduler-sheet", ""),
                    part is null ? Spread() : Attr("data-scheduler", part),
                    model is null ? Spread() : model.Dir(),
                    model is null ? Spread() : model.Lang(),
                    Splat(attributes),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    new Follow
                    {
                        Close = () =>
                        {
                            if (open.Peek())
                            {
                                open.Value = false;
                                change?.Invoke(false);
                            }
                        },
                    },
                    new BzDrawerClose
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.IconSm,
                        Attributes = [Class("bz-scheduler-sheet-close"), Attr("data-scheduler", "sheet-close"), Attr("aria-label", () => model is null ? "Close" : model.T(ChromeText.Close))],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                    },
                    new BzDrawerHeader
                    {
                        Attributes = [Class("bz-scheduler-sheet-header")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDrawerTitle { Attributes = [Class("bz-scheduler-sheet-title")], ChildContent = title },
                            description is null ? Spread() : new BzDrawerDescription { ChildContent = new Slot(() => description) },
                        }),
                    },
                    Div(Class("bz-scheduler-sheet-body"), Attr("data-scheduler-sheet-body", ""), body is null ? Spread() : body),
                }),
            }),
        }.Render();
    }

    /// <summary>Inside the open sheet: the keyboard and the Back gesture, from mount to cleanup.</summary>
    private sealed class Follow : Component
    {
        public Action Close { get; set; } = null!;

        protected override Node Build()
        {
            var close = Close;
            var marker = Span(Attr("hidden", ""), Attr("data-scheduler-sheet-marker", ""));
#if NETWASM
            OnMount(() =>
            {
                try
                {
                    using var handle = BrowserDom.GetHandle(marker);
                    SchedulerJs.SheetAttach(handle, close);
                }
                catch (InvalidOperationException)
                {
                    // Not in a browser (a test, a prerender): nothing to follow.
                }
            });
            OnCleanup(() =>
            {
                try
                {
                    using var handle = BrowserDom.GetHandle(marker);
                    SchedulerJs.SheetDetach(handle);
                }
                catch (InvalidOperationException)
                {
                }
            });
#endif
            return marker;
        }
    }
}
