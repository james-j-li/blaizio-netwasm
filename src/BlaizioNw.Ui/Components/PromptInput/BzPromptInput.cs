// New here (not in upstream Blaizio): the composer of BzChat, usable on its own.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A prompt box for talking to a model: a text area that grows with its text, the files attached so
/// far, and a toolbar with an attach button, your own controls (<see cref="Toolbar"/>) and Send.
/// Enter sends and Shift+Enter starts a new line. While <see cref="Busy"/> the Send button becomes
/// Stop. On send it calls <see cref="OnSubmit"/> with the text and files, then empties itself.
/// </summary>
public sealed class BzPromptInput : Component
{
    private BzInputText? _field;

    /// <summary>Controlled text. Leave unset for uncontrolled.</summary>
    public Signal<string>? Value { get; set; }

    public string Placeholder { get; set; } = "Ask anything";

    /// <summary>Accessible name of the text area. Defaults to the placeholder.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>A reply is being written: Send turns into Stop and Enter does nothing. May be live (<see cref="ChatSession.Busy"/>).</summary>
    public Prop<bool> Busy { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>The text and files, when the person sends.</summary>
    public Action<ChatPrompt>? OnSubmit { get; set; }

    /// <summary>The person pressed Stop.</summary>
    public Action? OnStop { get; set; }

    /// <summary>Show the attach button. Defaults to true.</summary>
    public bool AllowAttachments { get; set; } = true;

    /// <summary>Native <c>accept</c> list for the attach button (<c>"image/*,.pdf"</c>).</summary>
    public string? Accept { get; set; }

    /// <summary>Per-file size ceiling in bytes; larger files are refused with <see cref="OnFilesRejected"/>.</summary>
    public long? MaxFileSize { get; set; }

    /// <summary>Most files one prompt may carry.</summary>
    public int? MaxFiles { get; set; }

    /// <summary>Files the attach button refused, and why.</summary>
    public Action<IReadOnlyList<AttachmentRejection>>? OnFilesRejected { get; set; }

    /// <summary>Your controls in the toolbar, after the attach button: a model picker, a tools toggle.</summary>
    public Slot? Toolbar { get; set; }

    public string SendLabel { get; set; } = "Send";

    public string StopLabel { get; set; } = "Stop";

    public string AttachLabel { get; set; } = "Attach files";

    /// <summary>Most rows the text area grows to before it scrolls. Defaults to 8.</summary>
    public int MaxRows { get; set; } = 8;

    /// <summary>Focus the text area when it appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Focuses the text area.</summary>
    public void Focus() => _field?.Focus();

    internal const string BaseClasses =
        "bz-prompt-input flex w-full min-w-0 flex-col gap-1 rounded-xl border border-input bg-background p-2 shadow-xs " +
        "transition-[color,box-shadow] has-[textarea:focus-visible]:border-ring has-[textarea:focus-visible]:ring-[3px] " +
        "has-[textarea:focus-visible]:ring-ring/50 data-[disabled]:opacity-60 dark:bg-input/30";

    // The text area drops bz-textarea's own frame: the prompt box is the frame. Its min-h-16 is
    // overridden (!), since the caller's classes are added, not merged.
    internal const string FieldClasses =
        "bz-prompt-input-field min-h-9! resize-none rounded-none border-0 bg-transparent px-1.5 py-1 text-sm shadow-none " +
        "overflow-y-auto focus-visible:ring-0 focus-visible:border-0 dark:bg-transparent";

    internal const string AttachClasses =
        "bz-prompt-input-attach relative inline-flex size-8 shrink-0 items-center justify-center overflow-hidden rounded-md " +
        "text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground " +
        "has-[input:focus-visible]:ring-[3px] has-[input:focus-visible]:ring-ring/50 data-[disabled]:opacity-50 [&_svg]:size-4";

    protected override Node Build()
    {
        var text = Value ?? new Signal<string>("");
        var files = new Signal<IReadOnlyList<ChatAttachment>>(Array.Empty<ChatAttachment>());
        var (busy, disabled) = (Busy, Disabled);
        var (onSubmit, onStop) = (OnSubmit, OnStop);
        var empty = new Computed<bool>(() => string.IsNullOrWhiteSpace(text.Value) && files.Value.Count == 0);

        void Submit()
        {
            if (busy.Value || disabled.Value || empty.Value)
            {
                return;
            }

            var prompt = new ChatPrompt(text.Peek().Trim(), files.Peek());
            Scheduler.Batch(() =>
            {
                text.Value = "";
                files.Value = Array.Empty<ChatAttachment>();
            });
            onSubmit?.Invoke(prompt);
        }

        Node Chip(ChatAttachment file) => new BzAttachment
        {
            Size = AttachmentSize.Sm,
            Attributes = [Attr("data-name", file.Name)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzAttachmentMedia { ChildContent = new Slot(() => new BzIcon { Icon = file.ContentType.StartsWith("image/", StringComparison.Ordinal) ? BzGlyphs.Photo : BzGlyphs.File }) },
                new BzAttachmentContent
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzAttachmentTitle { ChildContent = new Slot(() => file.Name) },
                        new BzAttachmentDescription { ChildContent = new Slot(() => ChatFormat.Size(file.Size)) },
                    }),
                },
                new BzAttachmentActions
                {
                    ChildContent = new Slot(() => new BzAttachmentAction
                    {
                        Attributes = [Attr("aria-label", "Remove " + file.Name)],
                        OnClick = () => files.Value = files.Peek().Where(f => !ReferenceEquals(f, file)).ToArray(),
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
                    }),
                },
            }),
        }.Render();

        var maxFiles = MaxFiles;
        _field = new BzInputText
        {
            Value = text,
            Rows = 1,
            Placeholder = Placeholder,
            Disabled = disabled,
            AutoFocus = AutoFocus,
            PreventKeys = "enter",
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" && !e.Shift)
                {
                    Submit();
                }
            },
            Attributes =
            [
                Class(FieldClasses),
                Attr("aria-label", AriaLabel ?? Placeholder),
                Attr("data-slot", "prompt-input-field"),
                Style("max-height:" + (MaxRows * 1.5 + 0.5).ToString(System.Globalization.CultureInfo.InvariantCulture) + "rem"),
            ],
        };

        return Div(
            Attr("data-slot", "prompt-input"),
            Attr("data-busy", () => busy.Value ? "true" : null),
            Attr("data-disabled", () => disabled.Value ? "" : null),
            Primitive.Splat(Attributes, BaseClasses),
            When(() => files.Value.Count > 0, () => new BzAttachmentGroup
            {
                Attributes = [Attr("data-slot", "prompt-input-attachments"), Class("px-1 pt-1")],
                ChildContent = new Slot(() => Each(() => files.Value, f => f, Chip)),
            }.Render()),
            _field,
            Div(Attr("data-slot", "prompt-input-toolbar"), Class("flex min-w-0 items-center gap-1"),
                AllowAttachments
                    ? new BaseAttachmentDropzone
                    {
                        Accept = Accept,
                        MaxFileSize = MaxFileSize,
                        Disabled = new Prop<bool>(() => disabled.Value || busy.Value),
                        AriaLabel = AttachLabel,
                        OnFilesAccepted = picked =>
                        {
                            var all = files.Peek().Concat(picked.Select(ChatAttachment.From));
                            files.Value = (maxFiles is { } max ? all.Take(max) : all).ToArray();
                        },
                        OnFilesRejected = OnFilesRejected,
                        Attributes = [Class(AttachClasses), Attr("data-slot", "prompt-input-attach"), Attr("title", AttachLabel)],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Paperclip }),
                    }.Render()
                    : Spread(),
                Toolbar is null ? Spread() : Toolbar,
                Div(Class("ms-auto")),
                When(
                    () => busy.Value,
                    () => new BzButton
                    {
                        Size = ButtonSize.IconSm,
                        Attributes = [Attr("data-slot", "prompt-input-stop"), Attr("aria-label", StopLabel), Class("rounded-full")],
                        OnClick = () => onStop?.Invoke(),
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Stop }),
                    }.Render(),
                    () => new BzButton
                    {
                        Size = ButtonSize.IconSm,
                        Disabled = new Prop<bool>(() => empty.Value || disabled.Value),
                        Attributes = [Attr("data-slot", "prompt-input-send"), Attr("aria-label", SendLabel), Class("rounded-full")],
                        OnClick = Submit,
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ArrowUp }),
                    }.Render())));
    }
}

internal static partial class ChatFormat
{
    public static string Size(long bytes) => bytes switch
    {
        < 1024 => bytes + " B",
        < 1024 * 1024 => (bytes / 1024) + " KB",
        _ => (bytes / (1024.0 * 1024.0)).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " MB",
    };
}
