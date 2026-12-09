// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The list of a <see cref="MailboxModel"/>'s visible threads: a search box, a bar of bulk actions
/// while threads are checked, and one row per thread (check box, avatar, senders, subject, a snippet
/// of the newest message, labels, time, an unread dot and a star). It is a <c>listbox</c>: the
/// arrow keys, Home and End move through the rows, Enter opens one, Space checks it; the open thread
/// is the selected option. Past <see cref="VirtualizeAbove"/> threads only the rows in view are in
/// the page (<see cref="BzVirtualizer{TItem}"/>).
/// </summary>
public sealed class BzMailList : Component
{
    public MailboxModel? Model { get; set; }

    /// <summary>Called with a thread's id when a row is opened. By default the model opens it.</summary>
    public Action<string>? OnOpen { get; set; }

    /// <summary>Shows the search box. On by default.</summary>
    public bool ShowSearch { get; set; } = true;

    /// <summary>From how many visible threads the list renders only the rows in view. Default 300.</summary>
    public int VirtualizeAbove { get; set; } = 300;

    /// <summary>The list's accessible name.</summary>
    public string AriaLabel { get; set; } = "Conversations";

    /// <summary>What shows when no thread matches. A plain line by default.</summary>
    public Slot? Empty { get; set; }

    internal const string RowClasses =
        "group/mail-row relative flex min-w-0 cursor-pointer gap-3 border-b border-border/60 py-3 ps-1 pe-3 text-start outline-none " +
        "transition-colors hover:bg-muted/60 aria-selected:bg-primary/[0.07] data-[active]:shadow-[inset_0_0_0_2px_var(--ring)] " +
        "data-[checked]:bg-primary/[0.04]";

    internal const string IconButtonClasses =
        "inline-flex size-8 shrink-0 items-center justify-center rounded-md text-muted-foreground outline-none transition-colors " +
        "hover:bg-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 pointer-coarse:size-11 [&_svg]:size-4";

    internal const string CheckClasses =
        "flex size-4 shrink-0 items-center justify-center rounded-[4px] border border-input bg-background text-primary-foreground shadow-xs " +
        "group-aria-checked/mail-check:border-primary group-aria-checked/mail-check:bg-primary group-aria-[checked=mixed]/mail-check:border-primary " +
        "group-aria-[checked=mixed]/mail-check:bg-primary [&_svg]:size-3.5";

    protected override Node Build()
    {
        var model = Model ?? throw new InvalidOperationException("BzMailList needs a Model.");
        var onOpen = OnOpen ?? model.Open;
        var (showSearch, threshold, label, empty) = (ShowSearch, VirtualizeAbove, AriaLabel, Empty);
        var listId = UseId("bz-mail-list");
        var active = new Signal<string?>(null);
        var rows = new Dictionary<string, Element>(StringComparer.Ordinal);
        BzVirtualizer<int>? virtualizer = null;
        BzGuards.Install();

        string RowId(string threadId) => listId + "-" + Safe(threadId);

        // The row the keys act on: the one moved to, else the open one, else the first.
        string? Active()
        {
            var visible = model.Visible.Value;
            var a = active.Value;
            if (a is not null && visible.Any(t => t.Id == a))
            {
                return a;
            }

            var open = model.OpenThreadId.Value;
            return open is not null && visible.Any(t => t.Id == open) ? open : null;
        }

        void MoveTo(int index)
        {
            var visible = model.VisibleNow();
            if (visible.Count == 0)
            {
                return;
            }

            index = Math.Clamp(index, 0, visible.Count - 1);
            var id = visible[index].Id;
            active.Value = id;
            if (virtualizer is not null && visible.Count > threshold)
            {
                virtualizer.ScrollToIndex(index);
            }
            else if (rows.TryGetValue(id, out var el))
            {
                el.ScrollIntoView("nearest");
            }
        }

        void Key(DomEvent e)
        {
            var visible = model.VisibleNow();
            var current = active.Peek() ?? model.OpenThreadId.Peek();
            var index = current is null ? -1 : IndexOf(visible, current);
            switch (e.Key)
            {
                case "ArrowDown":
                    MoveTo(index + 1);
                    break;
                case "ArrowUp":
                    MoveTo(index < 0 ? 0 : index - 1);
                    break;
                case "Home":
                    MoveTo(0);
                    break;
                case "End":
                    MoveTo(visible.Count - 1);
                    break;
                case "Enter":
                    if (index >= 0)
                    {
                        onOpen(visible[index].Id);
                    }

                    break;
                case " ":
                    if (index >= 0)
                    {
                        model.ToggleSelected(visible[index].Id);
                    }

                    break;
            }
        }

        Node Row(MailThread t, Content[] extra)
        {
            var id = t.Id;
            var senders = t.Senders;
            bool IsMe(MailAddress a) => string.Equals(a.Email, model.Me.Email, StringComparison.OrdinalIgnoreCase);
            var who = senders.Count == 1 ? (IsMe(senders[0]) ? "me" : senders[0].Display) : string.Join(", ", senders.Select(a => IsMe(a) ? "me" : a.Display.Split(' ')[0]));
            if (senders.All(IsMe) && t.Latest.To.Count > 0)
            {
                who = "To: " + string.Join(", ", t.Latest.To.Select(a => a.Display));
            }

            var face = senders.FirstOrDefault(a => !IsMe(a)) ?? t.Latest.To.FirstOrDefault() ?? t.Latest.From;
            var row = Div(
                Attr("id", RowId(id)),
                Attr("role", "option"),
                Attr("data-slot", "mail-row"),
                Attr("data-thread", id),
                Attr("aria-selected", () => model.OpenThreadId.Value == id ? "true" : "false"),
                Attr("data-unread", () => model.Get(id) is { Unread: true } ? "" : null),
                Attr("data-active", () => Active() == id ? "" : null),
                Attr("data-checked", () => model.IsSelected(id) ? "" : null),
                Class(RowClasses),
                Spread(extra),
                On("click", () =>
                {
                    active.Value = id;
                    onOpen(id);
                }),
                // The check box: a 44px target on touch screens; it never takes the row's click.
                Button(
                    Attr("type", "button"),
                    Attr("role", "checkbox"),
                    Attr("tabindex", "-1"),
                    Attr("data-slot", "mail-row-check"),
                    Attr("aria-label", "Select: " + t.Subject),
                    Attr("aria-checked", () => model.IsSelected(id) ? "true" : "false"),
                    Class("group/mail-check -my-1 flex size-8 shrink-0 items-center justify-center self-start rounded-md outline-none pointer-coarse:-my-2 pointer-coarse:size-11"),
                    On("click", () => model.ToggleSelected(id), NetWasm.UI.Dom.ListenerFlags.StopPropagation),
                    Span(Class(CheckClasses), When(() => model.IsSelected(id), () => new BzIcon { Icon = BzGlyphs.Check }.Render()))),
                MailUi.Avatar(face, "mt-0.5"),
                Div(Class("flex min-w-0 flex-1 flex-col gap-0.5"),
                    Div(Class("flex min-w-0 items-baseline gap-2"),
                        Span(Attr("data-slot", "mail-row-from"),
                            Class("min-w-0 truncate text-sm text-foreground/80 group-data-[unread]/mail-row:font-semibold group-data-[unread]/mail-row:text-foreground"),
                            who),
                        t.Messages.Count > 1 ? Span(Class("shrink-0 text-xs text-muted-foreground"), t.Messages.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)) : Spread(),
                        t.HasAttachments ? new BzIcon { Icon = BzGlyphs.Paperclip, Attributes = [Class("size-3.5 shrink-0 text-muted-foreground"), Attr("aria-label", "Has attachments")] }.Render() : Spread(),
                        Span(Attr("data-slot", "mail-row-time"), Class("ms-auto shrink-0 text-xs tabular-nums text-muted-foreground group-data-[unread]/mail-row:font-medium group-data-[unread]/mail-row:text-foreground"),
                            MailFormat.Short(t.LastAt, model.Clock()))),
                    Div(Attr("data-slot", "mail-row-subject"),
                        Class("min-w-0 truncate text-sm text-foreground/90 group-data-[unread]/mail-row:font-semibold group-data-[unread]/mail-row:text-foreground"),
                        t.Subject),
                    Div(Class("flex min-w-0 items-center gap-1.5"),
                        Spread(t.Labels.Select(l => model.FindLabel(l)).Where(l => l is not null).Take(2).Select(l => (Content)MailUi.LabelChip(l!)).ToArray()),
                        Span(Attr("data-slot", "mail-row-snippet"), Class("min-w-0 truncate text-xs text-muted-foreground"), model.Snippet(t)))),
                Div(Class("-me-1 flex shrink-0 flex-col items-center justify-between self-stretch"),
                    Button(
                        Attr("type", "button"),
                        Attr("tabindex", "-1"),
                        Attr("data-slot", "mail-row-star"),
                        Attr("aria-label", "Star: " + t.Subject),
                        Attr("aria-pressed", () => model.Get(id) is { Starred: true } ? "true" : "false"),
                        Class(Tw.Merge(IconButtonClasses, "-my-1 aria-pressed:text-amber-500 pointer-coarse:-my-2")),
                        On("click", () => model.ToggleStar(id), NetWasm.UI.Dom.ListenerFlags.StopPropagation),
                        When(() => model.Get(id) is { Starred: true },
                            () => new BzIcon { Icon = BzGlyphs.StarFilled }.Render(),
                            () => new BzIcon { Icon = BzGlyphs.Star }.Render())),
                    Span(Attr("data-slot", "mail-row-dot"), Attr("aria-hidden", "true"),
                        Class("mb-1 size-2 rounded-full bg-primary opacity-0 group-data-[unread]/mail-row:opacity-100"))));
            rows[id] = row;
            OnCleanup(() =>
            {
                if (rows.TryGetValue(id, out var e) && ReferenceEquals(e, row))
                {
                    rows.Remove(id);
                }
            });
            return row;
        }

        var selectAll = Button(
            Attr("type", "button"),
            Attr("role", "checkbox"),
            Attr("data-slot", "mail-select-all"),
            Attr("aria-label", "Select all"),
            Attr("aria-checked", () =>
            {
                var n = model.Selected.Value.Count;
                var visible = model.Visible.Value;
                return n == 0 ? "false" : visible.Count > 0 && visible.All(t => model.Selected.Value.Contains(t.Id)) ? "true" : "mixed";
            }),
            Class("group/mail-check flex size-8 shrink-0 items-center justify-center rounded-md outline-none focus-visible:ring-2 focus-visible:ring-ring/50 pointer-coarse:size-11"),
            On("click", model.ToggleSelectAll),
            Span(Class(CheckClasses),
                When(() => model.Selected.Value.Count > 0, () => Div(Class("contents"),
                    When(() => model.Visible.Value.All(t => model.Selected.Value.Contains(t.Id)),
                        () => new BzIcon { Icon = BzGlyphs.Check }.Render(),
                        () => new BzIcon { Icon = BzGlyphs.Minus }.Render())))));

        Content Bulk(string slot, Icon icon, string text, Action run) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Sm,
            Attributes = [Attr("data-slot", slot), Attr("aria-label", text), Attr("title", text), Class("shrink-0 px-2 pointer-coarse:h-11 pointer-coarse:min-w-11")],
            OnClick = run,
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, Span(Class("hidden sm:inline"), text) }),
        };

        IReadOnlyList<string> Checked() => model.Selected.Peek();

        var listbox = Div(
            Attr("id", listId),
            Attr("role", "listbox"),
            Attr("tabindex", "0"),
            Attr("aria-label", label),
            Attr("aria-multiselectable", "false"),
            Attr("data-slot", "mail-list-rows"),
            Attr("data-bz-prevent-keys", "up, down, home, end, space"),
            Attr("aria-activedescendant", () => Active() is { } a ? RowId(a) : null),
            Class("relative min-h-0 flex-1 overflow-y-auto overscroll-contain outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring/50"),
            On("keydown", Key),
            When(() => model.Visible.Value.Count == 0, () => Div(
                Attr("data-slot", "mail-list-empty"),
                Class("flex flex-col items-center gap-2 px-4 py-12 text-center text-sm text-muted-foreground"),
                empty is not null ? (Content)empty : Text(() => model.Search.Value.Trim().Length > 0 ? "No conversations match your search." : "Nothing here."))),
            When(() => model.Visible.Value.Count > threshold,
                // Virtualized by position: BzVirtualizer<int> is code an app usually has already (each
                // type a generic component is made for adds its own copy to the download).
                () => (virtualizer = new BzVirtualizer<int>
                {
                    Items = new Prop<IReadOnlyList<int>>(() => Positions(model.Visible.Value.Count)),
                    Dynamic = true,
                    ItemSize = 88,
                    Viewport = "#" + listId,
                    // The thread at a position changes with the search or the folder: the row follows it.
                    ChildContent = ctx => Div(Spread(ctx.Attributes), Each<MailThread, string>(
                        () => model.Visible.Value is var v && ctx.Item < v.Count ? new[] { v[ctx.Item] } : Array.Empty<MailThread>(),
                        t => RowKey(t),
                        t => Row(t, []))),
                }).Render(),
                () => Div(Class("contents"), Each<MailThread, string>(() => model.Visible.Value, t => RowKey(t), t => Row(t, [])))));

        return Div(
            Attr("data-slot", "mail-list"),
            Primitive.Splat(Attributes, "bz-mail-list flex min-h-0 min-w-0 flex-col"),
            Div(Attr("data-slot", "mail-list-toolbar"), Class("flex min-w-0 items-center gap-2 border-b border-border/70 py-2 ps-1 pe-3"),
                selectAll,
                showSearch
                    ? new BzInputText
                    {
                        Value = model.Search,
                        Type = "search",
                        Placeholder = "Search mail",
                        DebounceDelay = 120,
                        Attributes =
                        [
                            Attr("aria-label", "Search mail"),
                            Attr("data-slot", "mail-search"),
                            Class("h-9 min-w-0 flex-1 rounded-md border border-input bg-transparent px-3 text-base shadow-xs sm:text-sm pointer-coarse:h-11"),
                        ],
                    }.Render()
                    : Div(Class("flex-1"))),
            When(() => model.Selected.Value.Count > 0, () => Div(
                Attr("role", "toolbar"),
                Attr("aria-label", "Selected conversations"),
                Attr("data-slot", "mail-bulk-bar"),
                Class("flex min-w-0 items-center gap-0.5 overflow-x-auto border-b border-border/70 bg-muted/40 px-2 py-1 [scrollbar-width:none]"),
                Span(Attr("data-slot", "mail-bulk-count"), Class("shrink-0 px-1 text-sm font-medium tabular-nums"),
                    Text(() => model.Selected.Value.Count + " selected")),
                Div(Class("ms-auto")),
                Bulk("mail-bulk-read", BzGlyphs.MailOpened, "Mark read", () => model.MarkRead(Checked())),
                Bulk("mail-bulk-unread", BzGlyphs.Mail, "Mark unread", () => model.MarkRead(Checked(), false)),
                Bulk("mail-bulk-archive", BzGlyphs.Archive, "Archive", () => model.Archive(Checked())),
                Bulk("mail-bulk-delete", BzGlyphs.Trash, "Delete", () => model.Delete(Checked())),
                model.Labels.Count == 0 ? Spread() : new BzDropdownMenu
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDropdownMenuTrigger
                        {
                            RenderAs = new Slot<BzRenderProps>(p => new BzButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ButtonSize.Sm,
                                Attributes = [Attr("data-slot", "mail-bulk-label"), Attr("aria-label", "Label"), Class("shrink-0 px-2 pointer-coarse:h-11 pointer-coarse:min-w-11"), Splat(p.Attributes)],
                                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Tag }, Span(Class("hidden sm:inline"), "Label") }),
                            }),
                        },
                        new BzDropdownMenuContent
                        {
                            ChildContent = new Slot(() => model.Labels.Select(l => (Content)new BzDropdownMenuItem
                            {
                                Attributes = [Attr("data-label", l.Id)],
                                OnSelect = _ => model.ApplyLabel(Checked(), l.Id),
                                ChildContent = new Slot(() => new Content[] { Span(Class(MailUi.DotClass(l.Color))), l.Name }),
                            }).ToArray()),
                        },
                    }),
                }.Render(),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.IconSm,
                    Attributes = [Attr("data-slot", "mail-bulk-clear"), Attr("aria-label", "Clear selection"), Class("shrink-0 pointer-coarse:size-11")],
                    OnClick = model.ClearSelection,
                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                }.Render())),
            listbox,
            Div(Attr("aria-live", "polite"), Class("sr-only"),
                Text(() => model.Visible.Value.Count == 1 ? "1 conversation" : model.Visible.Value.Count + " conversations")));
    }

    // A row is rebuilt when its messages or labels change; read state and the star update in place.
    private static string RowKey(MailThread t) => t.Id + "\u0001" + t.Messages.Count + "\u0001" + string.Join(",", t.Labels) + "\u0001" + t.Subject;

    private static int[] _positions = [];

    private static IReadOnlyList<int> Positions(int count)
    {
        if (_positions.Length != count)
        {
            var p = new int[count];
            for (var i = 0; i < count; i++)
            {
                p[i] = i;
            }

            _positions = p;
        }

        return _positions;
    }

    private static int IndexOf(IReadOnlyList<MailThread> list, string id)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private static string Safe(string id)
    {
        var sb = new StringBuilder(id.Length);
        foreach (var c in id)
        {
            sb.Append((c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9') || c is '-' or '_' ? c : '-');
        }

        return sb.ToString();
    }
}
