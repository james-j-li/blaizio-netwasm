// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Writes a message: To, Cc and Bcc as chips (<see cref="BzInputTags"/>; an address that is not an
/// email shows in red and holds Send back), a subject, the body in a <see cref="BzRichTextEditor"/>
/// (Markdown), attachments by picking or dropping files, and Send, Save draft and Discard. It is
/// inline: put it in a <see cref="BzDialog"/> on a wide screen or a full-height <see cref="BzSheet"/>
/// on a phone. The draft is in signals (<see cref="To"/>, <see cref="Subject"/>, <see cref="Body"/>...)
/// the app may read and write, and <see cref="Editor"/> is the editor, so an assistant can stream a
/// draft into it (<see cref="BzRichTextEditor.AppendText"/>).
/// </summary>
public sealed class BzMailComposer : Component
{
    private BzRichTextEditor? _editor;

    /// <summary>The draft it starts with (a reply, a forward). Applied when it builds.</summary>
    public MailDraft? Initial { get; set; }

    /// <summary>Called with the draft when Send is pressed and every address is valid.</summary>
    public Action<MailDraft>? OnSend { get; set; }

    /// <summary>Called by Discard. The fields are cleared first.</summary>
    public Action? OnDiscard { get; set; }

    /// <summary>Called by Save draft. Without it the button does not show.</summary>
    public Action<MailDraft>? OnSaveDraft { get; set; }

    /// <summary>Your own controls at the end of the editor's toolbar ("Draft with AI").</summary>
    public Slot? ToolbarExtra { get; set; }

    /// <summary>Your own content in the bar with Send (a status line, a "Scheduled" note).</summary>
    public Slot? Footer { get; set; }

    public string Placeholder { get; set; } = "Write your message…";

    /// <summary>The editor's minimum height, as CSS. Default 10rem.</summary>
    public string MinHeight { get; set; } = "10rem";

    /// <summary>Starts with Cc and Bcc shown (they also show when the draft has any).</summary>
    public bool ShowCc { get; set; }

    public Signal<IReadOnlyList<string>> To { get; } = new(Array.Empty<string>());

    public Signal<IReadOnlyList<string>> Cc { get; } = new(Array.Empty<string>());

    public Signal<IReadOnlyList<string>> Bcc { get; } = new(Array.Empty<string>());

    public Signal<string> Subject { get; } = new("");

    /// <summary>The body as Markdown.</summary>
    public Signal<string> Body { get; } = new("");

    public Signal<IReadOnlyList<MailAttachment>> Attachments { get; } = new(Array.Empty<MailAttachment>());

    /// <summary>The thread the draft answers, if any.</summary>
    public Signal<string?> ThreadId { get; } = new(null);

    /// <summary>The body's editor: stream text into it, focus it, run a command.</summary>
    public BzRichTextEditor Editor => _editor ??= new BzRichTextEditor();

    /// <summary>The draft as it is now (not tracked).</summary>
    public MailDraft Draft => new()
    {
        To = To.Peek(),
        Cc = Cc.Peek(),
        Bcc = Bcc.Peek(),
        Subject = Subject.Peek(),
        BodyMarkdown = Body.Peek(),
        Attachments = Attachments.Peek(),
        ThreadId = ThreadId.Peek(),
    };

    /// <summary>Puts a draft in the fields.</summary>
    public void Load(MailDraft draft)
    {
        To.Value = draft.To;
        Cc.Value = draft.Cc;
        Bcc.Value = draft.Bcc;
        Subject.Value = draft.Subject;
        Body.Value = draft.BodyMarkdown;
        Attachments.Value = draft.Attachments;
        ThreadId.Value = draft.ThreadId;
    }

    /// <summary>Empties every field.</summary>
    public void Clear() => Load(new MailDraft());

    protected override Node Build()
    {
        if (Initial is { } initial)
        {
            Load(initial);
        }

        var (onSend, onDiscard, onSave, footer) = (OnSend, OnDiscard, OnSaveDraft, Footer);
        var showCc = new Signal<bool>(ShowCc || Cc.Peek().Count > 0 || Bcc.Peek().Count > 0);
        var pendingTo = new Signal<string>("");
        var pendingCc = new Signal<string>("");
        var pendingBcc = new Signal<string>("");
        var tried = new Signal<bool>(false);
        var id = UseId("bz-mail-composer");

        IEnumerable<string> With(IReadOnlyList<string> values, string pending) =>
            pending.Trim().Length == 0 ? values : values.Append(pending.Trim());

        IReadOnlyList<string> Invalid() => With(To.Value, pendingTo.Value).Concat(With(Cc.Value, pendingCc.Value)).Concat(With(Bcc.Value, pendingBcc.Value))
            .Where(a => MailAddress.Parse(a) is null).ToArray();

        bool HasRecipient() => With(To.Value, pendingTo.Value).Concat(With(Cc.Value, pendingCc.Value)).Concat(With(Bcc.Value, pendingBcc.Value)).Any();

        // Text typed after the last chip counts as an address when the message goes.
        void Commit()
        {
            void One(Signal<IReadOnlyList<string>> values, Signal<string> pending)
            {
                var p = pending.Peek().Trim().TrimEnd(',', ';').Trim();
                if (p.Length > 0)
                {
                    values.Value = [.. values.Peek(), p];
                }

                pending.Value = "";
            }

            One(To, pendingTo);
            One(Cc, pendingCc);
            One(Bcc, pendingBcc);
        }

        void Send()
        {
            tried.Value = true;
            Editor.Flush();
            Commit();
            var draft = Draft;
            if (draft.CanSend)
            {
                onSend?.Invoke(draft);
            }
        }

        Content Recipients(string label, string slot, Signal<IReadOnlyList<string>> values, Signal<string> pending, Content? trailing = null)
        {
            var inputId = id + "-" + slot;
            return Div(Attr("data-slot", "mail-composer-" + slot), Class("flex min-w-0 items-start gap-2 border-b border-border/70 py-1.5"),
                El("label", Attr("for", inputId), Class("w-10 shrink-0 pt-2 text-sm text-muted-foreground pointer-coarse:pt-3"), label),
                new BzInputTags
                {
                    Values = values,
                    Search = pending,
                    Delimiters = [",", ";"],
                    Placeholder = label == "To" ? "name@company.com" : null,
                    InputAttributes = [Attr("id", inputId), Attr("type", "email"), Attr("autocomplete", "email"), Attr("inputmode", "email")],
                    Attributes = [Class("min-w-0 flex-1 border-transparent! shadow-none! focus-within:ring-0! pointer-coarse:min-h-11")],
                    ChipContent = new Slot<string>(v => MailAddress.Parse(v) is null
                        ? Span(Attr("data-invalid", ""), Attr("title", "Not an email address"), Class("truncate text-destructive underline decoration-wavy decoration-destructive/60"), v)
                        : Span(Class("truncate"), v)),
                },
                trailing ?? Spread());
        }

        var editor = Editor;
        editor.Markdown = Body;
        editor.AriaLabel = "Message";
        editor.Placeholder = Placeholder;
        editor.MinHeight = MinHeight;
        editor.ModeSwitch = false;
        editor.ToolbarExtra = ToolbarExtra;
        editor.Attributes = [Attr("data-slot", "mail-composer-editor")];

        return Div(
            Attr("data-slot", "mail-composer"),
            Primitive.Splat(Attributes, "bz-mail-composer flex min-h-0 min-w-0 flex-col gap-3"),
            Div(Class("flex min-w-0 flex-col"),
                Recipients("To", "to", To, pendingTo, When(() => !showCc.Value, () => new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    Attributes = [Attr("data-slot", "mail-composer-show-cc"), Class("shrink-0 text-muted-foreground pointer-coarse:h-11")],
                    OnClick = () => showCc.Value = true,
                    ChildContent = new Slot(() => "Cc Bcc"),
                }.Render())),
                When(() => showCc.Value, () => Div(Class("contents"),
                    Recipients("Cc", "cc", Cc, pendingCc),
                    Recipients("Bcc", "bcc", Bcc, pendingBcc))),
                Div(Attr("data-slot", "mail-composer-subject"), Class("flex min-w-0 items-center gap-2 border-b border-border/70 py-1.5"),
                    El("label", Attr("for", id + "-subject"), Class("w-10 shrink-0 text-sm text-muted-foreground"), "Subject"),
                    new BzInputText
                    {
                        Value = Subject,
                        Attributes =
                        [
                            Attr("id", id + "-subject"),
                            Class("h-9 min-w-0 flex-1 border-0 bg-transparent px-2 text-base shadow-none outline-none sm:text-sm pointer-coarse:h-11"),
                        ],
                    }.Render())),
            editor.Render(),
            Div(Attr("data-slot", "mail-composer-errors"), Attr("aria-live", "polite"), Class("text-sm text-destructive empty:hidden"),
                Text(() =>
                {
                    var bad = Invalid();
                    if (bad.Count > 0)
                    {
                        return (bad.Count == 1 ? "Not an email address: " : "Not email addresses: ") + string.Join(", ", bad);
                    }

                    return tried.Value && !HasRecipient() ? "Add at least one recipient." : "";
                })),
            Div(Attr("data-slot", "mail-composer-attachments"), Class("flex min-w-0 flex-col gap-2"),
                When(() => Attachments.Value.Count > 0, () => new BzAttachmentGroup
                {
                    ChildContent = new Slot(() => Each(() => Attachments.Value, a => a, a => new BzAttachment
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
                            new BzAttachmentActions
                            {
                                ChildContent = new Slot(() => new BzAttachmentAction
                                {
                                    Attributes = [Attr("aria-label", "Remove " + a.Name), Class("pointer-coarse:size-11")],
                                    OnClick = () => Attachments.Value = Attachments.Peek().Where(x => x != a).ToArray(),
                                    ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                                }),
                            },
                        }),
                    }.Render())),
                }.Render()),
                new BzAttachmentDropzone
                {
                    AriaLabel = "Attach files",
                    MaxFileSize = 25_000_000,
                    Attributes = [Attr("data-slot", "mail-composer-dropzone"), Class("min-h-12! flex-row! gap-2! p-2.5! pointer-coarse:min-h-11!")],
                    OnFilesAccepted = files => Attachments.Value =
                        [.. Attachments.Peek(), .. files.Select(f => new MailAttachment(f.Name, f.Size, f.ContentType) { File = f })],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzIcon { Icon = BzGlyphs.Paperclip, Attributes = [Class("size-4!")] },
                        Span("Attach files, or drop them here"),
                    }),
                }),
            Div(Attr("data-slot", "mail-composer-footer"), Class("flex min-w-0 flex-wrap items-center gap-2"),
                new BzButton
                {
                    Attributes = [Attr("data-slot", "mail-composer-send"), Class("pointer-coarse:h-11")],
                    Disabled = new Prop<bool>(() => Invalid().Count > 0),
                    OnClick = Send,
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Send }, "Send" }),
                },
                onSave is null ? Spread() : new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Attributes = [Attr("data-slot", "mail-composer-save"), Class("pointer-coarse:h-11")],
                    OnClick = () =>
                    {
                        Editor.Flush();
                        onSave(Draft);
                    },
                    ChildContent = new Slot(() => "Save draft"),
                }.Render(),
                footer is null ? Spread() : Div(Class("flex min-w-0 items-center gap-2"), footer),
                new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Attributes = [Attr("data-slot", "mail-composer-discard"), Class("ms-auto text-muted-foreground pointer-coarse:h-11")],
                    OnClick = () =>
                    {
                        Clear();
                        onDiscard?.Invoke();
                    },
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Trash }, "Discard" }),
                }.Render()));
    }
}
