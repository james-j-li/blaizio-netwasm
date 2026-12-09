// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A conversation in the reading pane: a bar of actions (archive, delete, unread, star), the subject
/// and labels, one <see cref="BzMailMessage"/> card per message (the newest open, the others folded
/// to a line), and Reply, Reply all and Forward with room for your own buttons
/// (<see cref="Actions"/>: "Summarize", "Draft reply"). With <see cref="OnBack"/> it has a 44px Back
/// button, hidden inside a <see cref="BzMailbox"/> wide enough to show the list beside the thread.
/// </summary>
public sealed class BzMailThread : Component
{
    /// <summary>The thread shown (tracked). Null shows <see cref="Empty"/>.</summary>
    public Prop<MailThread?> Thread { get; set; }

    /// <summary>The mailbox, for the action bar and the labels' names. Optional.</summary>
    public MailboxModel? Model { get; set; }

    /// <summary>Called by Reply, Reply all and Forward.</summary>
    public Action<MailReplyKind, MailThread>? OnReply { get; set; }

    /// <summary>Shows a Back button that calls this (inside a mailbox, only while the list is hidden).</summary>
    public Action? OnBack { get; set; }

    /// <summary>Your own buttons beside Reply (AI actions, say).</summary>
    public Slot<MailThread>? Actions { get; set; }

    /// <summary>What shows when there is no thread.</summary>
    public Slot? Empty { get; set; }

    /// <summary>The level of the subject heading. Default 2.</summary>
    public int HeadingLevel { get; set; } = 2;

    protected override Node Build()
    {
        var thread = Thread;
        var (model, onReply, onBack, actions, empty, level) = (Model, OnReply, OnBack, Actions, Empty, Math.Clamp(HeadingLevel, 1, 6));

        Content Tool(string slot, Icon icon, string label, Action run, Func<bool>? pressed = null) => new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.IconSm,
            Attributes =
            [
                Attr("data-slot", slot),
                Attr("aria-label", label),
                Attr("title", label),
                pressed is null ? Spread() : Attr("aria-pressed", () => pressed() ? "true" : "false"),
                Class("pointer-coarse:size-11 aria-pressed:text-amber-500"),
            ],
            OnClick = run,
            ChildContent = new Slot(() => new BzIcon { Icon = icon }),
        };

        Content ReplyButton(MailThread t, MailReplyKind kind, Icon icon, string text, string slot) => new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            Attributes = [Attr("data-slot", slot), Class("pointer-coarse:h-11")],
            OnClick = () => onReply?.Invoke(kind, thread.Value ?? t),
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = icon }, text }),
        };

        Node View(MailThread t)
        {
            var id = t.Id;
            IReadOnlyList<MailLabel> Labels()
            {
                var list = new List<MailLabel>();
                foreach (var l in (thread.Value ?? t).Labels)
                {
                    if (model?.FindLabel(l) is { } label)
                    {
                        list.Add(label);
                    }
                }

                return list;
            }

            return Div(Class("flex min-h-0 min-w-0 flex-1 flex-col"),
                Div(Attr("data-slot", "mail-thread-bar"), Class("flex min-w-0 items-center gap-1 border-b border-border/70 px-2 py-1.5"),
                    onBack is null ? Spread() : Div(Class("@3xl/mailbox:hidden"),
                        new BzButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Attributes = [Attr("data-slot", "mail-thread-back"), Class("h-11 gap-1.5 px-2")],
                            OnClick = onBack,
                            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.ArrowLeft }, "Back" }),
                        }),
                    Div(Class("ms-auto flex items-center gap-0.5"),
                        model is null ? Spread() : Div(Class("contents"),
                            Tool("mail-thread-archive", BzGlyphs.Archive, "Archive", () => model.Archive([id])),
                            Tool("mail-thread-delete", BzGlyphs.Trash, "Delete", () => model.Delete([id])),
                            Tool("mail-thread-unread", BzGlyphs.Mail, "Mark unread", () =>
                            {
                                model.MarkRead([id], false);
                                model.OpenThreadId.Value = null;
                            }),
                            Tool("mail-thread-star", BzGlyphs.Star, "Star", () => model.ToggleStar(id), () => model.Get(id) is { Starred: true })))),
                Div(Attr("data-slot", "mail-thread-scroll"), Class("min-h-0 flex-1 overflow-y-auto overscroll-contain"),
                    Div(Class("mx-auto flex min-w-0 max-w-3xl flex-col gap-4 px-3 py-4 sm:px-5"),
                        Div(Class("flex min-w-0 flex-col gap-2"),
                            El("h" + level, Attr("data-slot", "mail-thread-subject"), Class("m-0 text-lg font-semibold leading-snug break-words"), t.Subject),
                            Div(Attr("data-slot", "mail-thread-labels"), Class("flex min-w-0 flex-wrap items-center gap-1.5"),
                                Each(Labels, l => l.Id, l => MailUi.LabelChip(l)),
                                Span(Class("text-xs text-muted-foreground"),
                                    Text(() => (thread.Value ?? t).Messages.Count == 1 ? "1 message" : (thread.Value ?? t).Messages.Count + " messages")))),
                        Div(Attr("data-slot", "mail-thread-messages"), Class("flex min-w-0 flex-col gap-3"),
                            Each(() => (thread.Value ?? t).Messages,
                                m => m.Id,
                                m => new BzMailMessage
                                {
                                    Message = m,
                                    DefaultOpen = ReferenceEquals(m, (thread.Value ?? t).Latest) || (thread.Value ?? t).Unread,
                                    Now = model?.Clock(),
                                }.Render())),
                        Div(Attr("data-slot", "mail-thread-actions"), Class("flex min-w-0 flex-wrap items-center gap-2 pt-1"),
                            ReplyButton(t, MailReplyKind.Reply, BzGlyphs.Reply, "Reply", "mail-reply"),
                            ReplyButton(t, MailReplyKind.ReplyAll, BzGlyphs.ReplyAll, "Reply all", "mail-reply-all"),
                            ReplyButton(t, MailReplyKind.Forward, BzGlyphs.Forward, "Forward", "mail-forward"),
                            actions is null ? Spread() : Div(Class("contents"), actions.With(t))))));
        }

        return El("article",
            Attr("data-slot", "mail-thread"),
            Attr("aria-label", () => thread.Value?.Subject ?? "No conversation"),
            Primitive.Splat(Attributes, "bz-mail-thread flex min-h-0 min-w-0 flex-col"),
            // Rebuilt per thread: a thread's own changes (a star, a reply) update in place.
            Each(() => thread.Value is { } t ? new[] { t.Id } : Array.Empty<string>(), x => x, _ => View(thread.Value!)),
            When(() => thread.Value is null, () => Div(
                Attr("data-slot", "mail-thread-empty"),
                Class("flex flex-1 flex-col items-center justify-center gap-2 p-8 text-center text-sm text-muted-foreground"),
                empty is not null ? (Content)empty : Div(Class("contents"),
                    new BzIcon { Icon = BzGlyphs.Inbox, Attributes = [Class("size-8 opacity-60")] },
                    P(Class("m-0"), "Select a conversation to read it.")))));
    }
}

/// <summary>
/// One message of a thread as a card: the sender, recipients and time in a header that folds and
/// unfolds it (folded, it shows a line of the text), the body rendered as Markdown, and the
/// attachments as cards.
/// </summary>
public sealed class BzMailMessage : Component
{
    public MailMessage? Message { get; set; }

    /// <summary>Open (controlled). Leave unset to use <see cref="DefaultOpen"/>.</summary>
    public Signal<bool>? Open { get; set; }

    public bool DefaultOpen { get; set; } = true;

    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>"Now", for the time. Defaults to the clock.</summary>
    public DateTimeOffset? Now { get; set; }

    protected override Node Build()
    {
        var m = Message ?? throw new InvalidOperationException("BzMailMessage needs a Message.");
        var open = new Controllable<bool>(Open, DefaultOpen, OnOpenChange);
        var now = Now ?? DateTimeOffset.Now;
        var bodyId = UseId("bz-mail-message");
        var plain = Markdown.ToPlainText(m.BodyMarkdown).Replace('\n', ' ').Trim();
        var to = string.Join(", ", m.To.Select(a => a.Display));
        var cc = m.Cc.Count == 0 ? "" : " · cc " + string.Join(", ", m.Cc.Select(a => a.Display));

        return Div(
            Attr("data-slot", "mail-message"),
            Attr("data-message", m.Id),
            Attr("data-state", () => open.Value ? "open" : "closed"),
            Primitive.Splat(Attributes, "bz-mail-message min-w-0 rounded-xl border border-border/70 bg-card"),
            Button(
                Attr("type", "button"),
                Attr("data-slot", "mail-message-header"),
                Attr("aria-expanded", () => open.Value ? "true" : "false"),
                Attr("aria-controls", bodyId),
                Class("flex w-full min-w-0 items-start gap-3 rounded-xl px-3 py-3 text-start outline-none focus-visible:ring-2 focus-visible:ring-ring/50 sm:px-4"),
                On("click", () => open.Set(!open.Value)),
                MailUi.Avatar(m.From),
                Div(Class("flex min-w-0 flex-1 flex-col gap-0.5"),
                    Div(Class("flex min-w-0 items-baseline gap-2"),
                        Span(Attr("data-slot", "mail-message-from"), Class("min-w-0 truncate text-sm font-semibold"), m.From.Display),
                        Span(Class("hidden min-w-0 truncate text-xs text-muted-foreground sm:inline"), "<" + m.From.Email + ">"),
                        Span(Attr("title", MailFormat.Full(m.SentAt)), Class("ms-auto shrink-0 text-xs tabular-nums text-muted-foreground"), MailFormat.Short(m.SentAt, now))),
                    When(() => open.Value,
                        () => Div(Attr("data-slot", "mail-message-to"), Class("min-w-0 truncate text-xs text-muted-foreground"), "to " + to + cc),
                        () => Div(Attr("data-slot", "mail-message-snippet"), Class("min-w-0 truncate text-xs text-muted-foreground"), plain)))),
            When(() => open.Value, () => Div(
                Attr("id", bodyId),
                Attr("data-slot", "mail-message-body"),
                Class("flex min-w-0 flex-col gap-3 px-3 pb-4 sm:px-4 sm:ps-16"),
                new BzMarkdown { Text = m.BodyMarkdown },
                m.Attachments.Count == 0 ? Spread() : new BzAttachmentGroup
                {
                    Attributes = [Attr("data-slot", "mail-message-attachments")],
                    ChildContent = new Slot(() => m.Attachments.Select(a => (Content)new BzAttachment
                    {
                        Attributes = [Attr("data-name", a.Name)],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzAttachmentMedia { ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.File }) },
                            new BzAttachmentContent
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzAttachmentTitle { ChildContent = new Slot(() => a.Name) },
                                    new BzAttachmentDescription { ChildContent = new Slot(() => a.SizeText) },
                                }),
                            },
                        }),
                    }).ToArray()),
                }.Render())));
    }
}
