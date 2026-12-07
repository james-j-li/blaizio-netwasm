// Not in upstream Blaizio: the bell in a top bar. A count of unread items on it, and a popover
// listing them newest first with "Mark all as read", as in GitHub and Vercel.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>One notification. Replace it in the list with <c>Read = true</c> to mark it read.</summary>
public sealed record NotificationItem(string Id, string Title, string? Body = null, string? Time = null, bool Read = false)
{
    public StatusTone Tone { get; init; } = StatusTone.Primary;

    /// <summary>Where clicking it goes, in the app.</summary>
    public string? Href { get; init; }
}

/// <summary>
/// A bell button with the number of unread <see cref="Items"/>, opening a popover that lists them.
/// Opening one marks it read (and goes to its <see cref="NotificationItem.Href"/>); "Mark all as
/// read" clears the count. The app owns the list and adds to it.
/// </summary>
public sealed class BzNotificationCenter : Component
{
    public Signal<IReadOnlyList<NotificationItem>>? Items { get; set; }

    public Action<NotificationItem>? OnOpenItem { get; set; }

    public string Title { get; set; } = "Notifications";

    public string EmptyText { get; set; } = "You're all caught up.";

    protected override Node Build()
    {
        var items = Items ?? new Signal<IReadOnlyList<NotificationItem>>(Array.Empty<NotificationItem>());
        var (onOpen, title, emptyText) = (OnOpenItem, Title, EmptyText);
        var open = new Signal<bool>(false);
        int Unread() => items.Value.Count(n => !n.Read);

        void MarkRead(string? id) => items.Value = items.Peek().Select(n => id is null || n.Id == id ? n with { Read = true } : n).ToList();

        return new BzPopover
        {
            Open = open,
            Attributes = [Attr("data-slot", "notification-center"), Splat(Attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.IconSm,
                        Attributes =
                        [
                            Splat(p.Attributes),
                            Attr("data-slot", "notification-trigger"),
                            Attr("aria-label", () => Unread() == 0 ? title : $"{title}, {Unread()} unread"),
                            Class("relative text-muted-foreground hover:text-foreground"),
                        ],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzIcon { Icon = Bell },
                            When(() => Unread() > 0, () => Span(
                                Attr("data-slot", "notification-count"),
                                Class("absolute -end-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-primary px-1 text-[10px] font-semibold leading-none text-primary-foreground tabular-nums"),
                                Text(() => Unread() > 9 ? "9+" : Unread().ToString(System.Globalization.CultureInfo.InvariantCulture)))),
                        }),
                    }),
                },
                new BzPopoverContent
                {
                    Align = Align.End,
                    Attributes = [Class("w-80 !gap-0 !p-0")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        Div(Class("flex items-center justify-between gap-2 border-b border-border/70 px-3 py-2"),
                            Span(Class("text-sm font-semibold"), title),
                            When(() => Unread() > 0, () => Button(
                                Attr("type", "button"),
                                Attr("data-slot", "notification-mark-all"),
                                Class("rounded-sm text-xs text-primary outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring/50"),
                                On("click", () => MarkRead(null)),
                                "Mark all as read"))),
                        When(
                            () => items.Value.Count == 0,
                            () => P(Class("m-0 px-3 py-8 text-center text-sm text-muted-foreground"), emptyText),
                            () => Ul(Class("m-0 max-h-96 list-none overflow-y-auto px-0 py-1"),
                                Each(
                                    () => items.Value.ToList(),
                                    n => n.Id + (n.Read ? ":r" : ""),
                                    n => Li(Button(
                                        Attr("type", "button"),
                                        Attr("data-slot", "notification-item"),
                                        Attr("data-read", n.Read ? "true" : "false"),
                                        Class("flex w-full gap-3 px-3 py-2.5 text-start outline-none hover:bg-muted/60 focus-visible:bg-muted/60"),
                                        On("click", () =>
                                        {
                                            MarkRead(n.Id);
                                            open.Value = false;
                                            onOpen?.Invoke(n);
                                            if (n.Href is { } href)
                                            {
                                                BzNav.Go(href);
                                            }
                                        }),
                                        Span(Class("mt-1.5"), n.Read ? Span(Class("block size-2")) : new BzStatusDot { Tone = n.Tone }.Render()),
                                        Span(Class("flex min-w-0 flex-1 flex-col gap-0.5"),
                                            Span(Class("text-sm " + (n.Read ? "text-muted-foreground" : "font-medium text-foreground")), n.Title),
                                            n.Body is null ? Spread() : Span(Class("line-clamp-2 text-xs text-muted-foreground"), n.Body),
                                            n.Time is null ? Spread() : Span(Class("text-[11px] text-muted-foreground/80"), n.Time))))))),
                    }),
                },
            }),
        }.Render();
    }

    /// <summary>Tabler "bell" (MIT), outline.</summary>
    public static readonly Icon Bell = new("""<path d="M10 5a2 2 0 1 1 4 0a7 7 0 0 1 4 6v3a4 4 0 0 0 2 3h-16a4 4 0 0 0 2 -3v-3a7 7 0 0 1 4 -6" /><path d="M9 17v1a3 3 0 0 0 6 0v-1" />""", IconKind.Outline);
}
