// Not in upstream Blaizio: a page-wide strip for one message that concerns the whole app (a
// maintenance window, a trial ending, a new feature), above the top bar or the page. BzAlert is the
// in-content callout; this one spans the width and can be dismissed.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A full-width announcement: an optional bold <see cref="Title"/>, the message, an
/// <see cref="Action"/> (a link or button) and, with <see cref="Dismissible"/>, a close button that
/// sets <see cref="Open"/> to false.
/// </summary>
public sealed class BzBanner : Component
{
    public StatusTone Tone { get; set; } = StatusTone.Primary;

    public string? Title { get; set; }

    public Slot? ChildContent { get; set; }

    public Slot? Action { get; set; }

    public bool Dismissible { get; set; }

    public Signal<bool>? Open { get; set; }

    public Action? OnDismiss { get; set; }

    protected override Node Build()
    {
        var open = Open ?? new Signal<bool>(true);
        var (tone, title, child, action, dismissible, onDismiss) = (Tone, Title, ChildContent, Action, Dismissible, OnDismiss);
        var attributes = Attributes;
        var surface = tone switch
        {
            StatusTone.Neutral => "border-border bg-muted/60 text-foreground",
            _ => "border-transparent " + StatusTones.Soft(tone),
        };
        return Contents.Of([], new Slot(() => When(() => open.Value, () => Div(
            Attr("data-slot", "banner"),
            Attr("data-tone", StatusTones.Kebab(tone)),
            Attr("role", tone is StatusTone.Danger or StatusTone.Warning ? "alert" : "status"),
            Primitive.Splat(attributes, "bz-banner flex items-center gap-3 border-b px-4 py-2 text-sm " + surface),
            Div(Class("flex min-w-0 flex-1 flex-wrap items-center justify-center gap-x-2 gap-y-1 text-center"),
                title is null ? Spread() : Strong(Class("font-semibold"), title),
                child is null ? Spread() : Span(Class("text-foreground/80"), child),
                action is null ? Spread() : Span(Class("inline-flex items-center"), action)),
            dismissible
                ? Button(
                    Attr("type", "button"),
                    Attr("data-slot", "banner-close"),
                    Attr("aria-label", "Dismiss"),
                    Class("inline-flex size-6 shrink-0 items-center justify-center rounded-md opacity-70 outline-none hover:bg-foreground/5 hover:opacity-100 focus-visible:ring-2 focus-visible:ring-ring/50"),
                    On("click", () =>
                    {
                        open.Value = false;
                        onDismiss?.Invoke();
                    }),
                    new BzIcon { Icon = BzGlyphs.X, Attributes = [Class("size-4")] })
                : Spread()))));
    }
}
