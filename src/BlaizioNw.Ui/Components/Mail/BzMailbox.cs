// New here (not in upstream Blaizio).
using System;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A mail client's main view over a <see cref="MailboxModel"/>: a rail of folders and labels once the
/// mailbox is 64rem wide (a row of folder chips when narrower), the <see cref="BzMailList"/>, and the
/// open thread in a <see cref="BzMailThread"/> beside it from 48rem. The widths are the mailbox's own
/// (container queries), so it fits beside an app's sidebar. Narrower, the list and the thread take
/// turns, switched by <see cref="MailboxModel.OpenThreadId"/>, and the thread has a 44px Back button. Give it a height (it fills its box). To make the browser's Back close a thread on a
/// phone, route it: set <see cref="OnOpenChange"/> to navigate, and set the model's
/// <c>OpenThreadId</c> from the route.
/// </summary>
public sealed class BzMailbox : Component
{
    public MailboxModel? Model { get; set; }

    /// <summary>
    /// Called with a thread's id when one is opened, and null by Back. By default the model opens it;
    /// set this to navigate instead (then open it from the route with <see cref="MailboxModel.Open"/>).
    /// </summary>
    public Action<string?>? OnOpenChange { get; set; }

    /// <summary>Called by Compose. Without it the button does not show.</summary>
    public Action? OnCompose { get; set; }

    /// <summary>Called by a thread's Reply, Reply all and Forward.</summary>
    public Action<MailReplyKind, MailThread>? OnReply { get; set; }

    /// <summary>Your own buttons beside Reply in the open thread (AI actions).</summary>
    public Slot<MailThread>? ThreadActions { get; set; }

    /// <summary>The folders the rail lists, in order. All by default.</summary>
    public MailFolder[]? Folders { get; set; }

    /// <summary>The list's accessible name and the rail's heading.</summary>
    public string Title { get; set; } = "Mail";

    /// <summary>From how many visible threads the list renders only the rows in view.</summary>
    public int VirtualizeAbove { get; set; } = 300;

    private static readonly MailFolder[] AllFolders = [MailFolder.Inbox, MailFolder.Starred, MailFolder.Sent, MailFolder.Drafts, MailFolder.Archive, MailFolder.Trash];

    internal static Icon FolderIcon(MailFolder f) => f switch
    {
        MailFolder.Inbox => BzGlyphs.Inbox,
        MailFolder.Starred => BzGlyphs.Star,
        MailFolder.Sent => BzGlyphs.Send,
        MailFolder.Drafts => BzGlyphs.Pencil,
        MailFolder.Archive => BzGlyphs.Archive,
        _ => BzGlyphs.Trash,
    };

    protected override Node Build()
    {
        var model = Model ?? throw new InvalidOperationException("BzMailbox needs a Model.");
        var (onOpenChange, onCompose, onReply, actions, title, threshold) = (OnOpenChange, OnCompose, OnReply, ThreadActions, Title, VirtualizeAbove);
        var folders = Folders ?? AllFolders;

        void Open(string? id)
        {
            if (onOpenChange is not null)
            {
                onOpenChange(id);
            }
            else
            {
                model.Open(id);
            }
        }

        string Count(MailFolder f)
        {
            var n = f == MailFolder.Drafts ? model.Threads.Value.Count(t => t.Folder == MailFolder.Drafts) : model.UnreadCount(f);
            return n == 0 || f is MailFolder.Sent or MailFolder.Archive or MailFolder.Trash ? "" : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        void Show(MailFolder f)
        {
            model.ShowFolder(f);
            if (model.OpenThreadId.Peek() is { } open && model.Find(open) is { } t && !MailboxModel.InFolder(t, f))
            {
                Open(null);
            }
        }

        Content FolderRow(MailFolder f) => Button(
            Attr("type", "button"),
            Attr("data-slot", "mailbox-folder"),
            Attr("data-folder", f.ToString().ToLowerInvariant()),
            Attr("aria-current", () => model.Folder.Value == f && model.Label.Value is null ? "page" : null),
            Class("flex h-9 w-full min-w-0 items-center gap-2.5 rounded-md px-2.5 text-sm text-foreground/80 outline-none transition-colors " +
                "hover:bg-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 aria-[current=page]:bg-primary/10 " +
                "aria-[current=page]:font-medium aria-[current=page]:text-primary [&_svg]:size-4 [&_svg]:shrink-0"),
            On("click", () => Show(f)),
            new BzIcon { Icon = FolderIcon(f) },
            Span(Class("min-w-0 flex-1 truncate text-start"), f.ToString()),
            Span(Attr("data-slot", "mailbox-folder-count"), Class("shrink-0 text-xs tabular-nums text-muted-foreground"), Text(() => Count(f))));

        Content LabelRow(MailLabel l) => Button(
            Attr("type", "button"),
            Attr("data-slot", "mailbox-label"),
            Attr("data-label", l.Id),
            Attr("aria-pressed", () => model.Label.Value == l.Id ? "true" : "false"),
            Class("flex h-8 w-full min-w-0 items-center gap-2.5 rounded-md px-2.5 text-sm text-foreground/80 outline-none transition-colors " +
                "hover:bg-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 aria-pressed:bg-muted aria-pressed:font-medium aria-pressed:text-foreground"),
            On("click", () => model.ShowLabel(l.Id)),
            Span(Attr("aria-hidden", "true"), Class(MailUi.DotClass(l.Color))),
            Span(Class("min-w-0 flex-1 truncate text-start"), l.Name));

        Content Chip(MailFolder f) => Button(
            Attr("type", "button"),
            Attr("data-slot", "mailbox-folder-chip"),
            Attr("data-folder", f.ToString().ToLowerInvariant()),
            Attr("aria-pressed", () => model.Folder.Value == f ? "true" : "false"),
            Class(BzReleaseNotes.ChipClasses),
            On("click", () => Show(f)),
            f.ToString(),
            Span(Class("text-xs tabular-nums opacity-80 empty:hidden"), Text(() => Count(f))));

        var compose = onCompose is null ? null : new Func<string, Content>(classes => new BzButton
        {
            Attributes = [Attr("data-slot", "mailbox-compose"), Class(classes)],
            OnClick = onCompose,
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Pencil }, "Compose" }),
        });

        var rail = Div(Class("hidden @5xl/mailbox:flex"),
            El("nav",
                Attr("aria-label", title + " folders"),
                Attr("data-slot", "mailbox-folders"),
                Class("box-border flex w-56 shrink-0 flex-col gap-4 overflow-y-auto border-e border-border/70 p-3"),
                compose is null ? Spread() : compose("w-full justify-start"),
                Div(Class("flex flex-col gap-0.5"), Spread(folders.Select(FolderRow).ToArray())),
                model.Labels.Count == 0 ? Spread() : Div(Class("flex flex-col gap-0.5"),
                    Div(Class("px-2.5 pb-1 text-xs font-medium text-muted-foreground"), "Labels"),
                    Spread(model.Labels.Select(LabelRow).ToArray()))));

        var list = Div(
            Attr("data-slot", "mailbox-list-pane"),
            Class(() => model.OpenThreadId.Value is null
                ? "flex min-h-0 min-w-0 flex-1 flex-col @3xl/mailbox:w-[22rem] @3xl/mailbox:flex-none @3xl/mailbox:border-e @3xl/mailbox:border-border/70 @7xl/mailbox:w-[26rem]"
                : "hidden min-h-0 min-w-0 flex-1 flex-col @3xl/mailbox:flex @3xl/mailbox:w-[22rem] @3xl/mailbox:flex-none @3xl/mailbox:border-e @3xl/mailbox:border-border/70 @7xl/mailbox:w-[26rem]"),
            // Without the rail: the folders as one row of chips that swipes sideways inside itself.
            Div(Class("@5xl/mailbox:hidden"),
                Div(Attr("role", "group"), Attr("aria-label", title + " folders"), Attr("data-slot", "mailbox-folder-chips"),
                    Class("flex min-w-0 items-center gap-1.5 overflow-x-auto border-b border-border/70 px-3 py-2 [scrollbar-width:none]"),
                    compose is null ? Spread() : compose("h-8 shrink-0 rounded-full px-3 pointer-coarse:h-11"),
                    Spread(folders.Select(Chip).ToArray()))),
            new BzMailList
            {
                Model = model,
                OnOpen = id => Open(id),
                AriaLabel = title,
                VirtualizeAbove = threshold,
                Attributes = [Class("flex-1")],
            });

        var reading = Div(
            Attr("data-slot", "mailbox-reading-pane"),
            Class(() => model.OpenThreadId.Value is null
                ? "hidden min-h-0 min-w-0 flex-1 flex-col @3xl/mailbox:flex"
                : "flex min-h-0 min-w-0 flex-1 flex-col"),
            new BzMailThread
            {
                Thread = new Prop<MailThread?>(() => model.OpenThread.Value),
                Model = model,
                OnReply = onReply,
                OnBack = () => Open(null),
                Actions = actions,
                Attributes = [Class("flex-1")],
            });

        return Div(
            Attr("data-slot", "mailbox"),
            Attr("data-view", () => model.OpenThreadId.Value is null ? "list" : "thread"),
            Primitive.Splat(Attributes, "bz-mailbox @container/mailbox flex min-h-0 min-w-0 overflow-hidden rounded-xl border border-border/70 bg-card"),
            rail,
            list,
            reading);
    }
}
