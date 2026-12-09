// New here (not in upstream Blaizio).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A rich text editor whose value is Markdown. People write formatted text (or Markdown, which turns
/// into formatting as they type: <c># </c>, <c>- </c>, <c>**bold**</c>...); the app reads and writes
/// <see cref="Markdown"/>. The editing surface is a <c>contenteditable</c> owned by a small script
/// (<c>richText</c>, loaded on first use); the document goes through C#'s <see cref="BlaizioNw.Markdown"/>
/// both ways, so what the editor saves is canonical Markdown (<see cref="BlaizioNw.Markdown.Normalize"/>).
/// <see cref="RichTextMode.Source"/> edits the Markdown itself; <see cref="RichTextMode.Split"/>
/// (wide screens) shows the source beside a live preview. Undo, redo and IME composition are the
/// browser's own.
/// </summary>
public sealed class BzRichTextEditor : Component
{
    /// <summary>The document as Markdown (controlled). Leave unset to use <see cref="DefaultMarkdown"/>.</summary>
    public Signal<string>? Markdown { get; set; }

    public string DefaultMarkdown { get; set; } = "";

    /// <summary>Called with the new Markdown after an edit (debounced while typing).</summary>
    public Action<string>? OnChange { get; set; }

    /// <summary>Rich, Source or Split (controlled). Leave unset to use <see cref="DefaultMode"/>.</summary>
    public Signal<RichTextMode>? Mode { get; set; }

    public RichTextMode DefaultMode { get; set; } = RichTextMode.Rich;

    public Action<RichTextMode>? OnModeChange { get; set; }

    /// <summary>Shows the Rich / Source (/ Split on wide screens) switch. On by default.</summary>
    public bool ModeSwitch { get; set; } = true;

    public Prop<bool> ReadOnly { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>The editor's accessible name.</summary>
    public string AriaLabel { get; set; } = "Editor";

    /// <summary>Which controls the toolbar shows. <see cref="RichTextTools.None"/> hides it.</summary>
    public RichTextTools Tools { get; set; } = RichTextTools.Default;

    /// <summary>Your own controls at the end of the toolbar (an "AI draft" button, say).</summary>
    public Slot? ToolbarExtra { get; set; }

    /// <summary>The editing area's minimum height, as CSS.</summary>
    public string MinHeight { get; set; } = "12rem";

    /// <summary>Where the caret is (tracked): marks, block, link, undo and redo.</summary>
    public RichTextState State { get; } = new();

    private IBzScriptHandle? _handle;
    private Element? _content;
    private Controllable<string>? _markdown;
    private string _synced = "";

    /// <summary>Puts the caret back in the editor.</summary>
    public void Focus() => _handle?.Invoke("focus");

    /// <summary>Inserts Markdown at the caret as formatted content (one undo step).</summary>
    public void InsertMarkdown(string markdown) =>
        _handle?.Invoke("insertDoc", new BzArgs().String(MdJson.Write(BlaizioNw.Markdown.Parse(markdown))));

    /// <summary>
    /// Types plain text at the end (or at the caret): an AI draft streaming in, piece by piece. Each
    /// piece is an ordinary edit, so undo takes it back; a blank line starts a new paragraph.
    /// </summary>
    public void AppendText(string piece)
    {
        if (!string.IsNullOrEmpty(piece))
        {
            _handle?.Invoke("insertText", new BzArgs().String(piece));
        }
    }

    /// <summary>Runs a formatting command on the selection, as a toolbar button does.</summary>
    public void Exec(RichTextCommand command, string? argument = null) =>
        _handle?.Invoke("exec", new BzArgs().String(RichTextState.Name(command)).String(argument));

    /// <summary>Sends pending edits now (they are otherwise sent 150 ms after typing stops).</summary>
    public void Flush() => _handle?.Invoke("flush");

    // The surface's own look; the blocks inside it are styled in styles/rich-text.css.
    internal const string ContentClasses =
        "bz-rich-text-content relative min-w-0 whitespace-pre-wrap break-words px-4 py-3 text-base leading-relaxed outline-none " +
        "sm:text-sm data-[empty]:before:pointer-events-none data-[empty]:before:absolute " +
        "data-[empty]:before:content-[attr(data-placeholder)] data-[empty]:before:text-muted-foreground";

    internal const string BaseClasses =
        "bz-rich-text flex min-w-0 flex-col rounded-lg border border-input bg-background shadow-xs " +
        "focus-within:border-ring focus-within:ring-[3px] focus-within:ring-ring/50 data-[readonly]:bg-muted/30";

    internal const string SourceClasses =
        "!min-h-0 !rounded-none !border-0 !bg-transparent !px-4 !py-3 font-mono !text-base !shadow-none sm:!text-sm " +
        "!ring-0 focus-visible:!ring-0 resize-none";

    protected override Node Build()
    {
        var scripts = BzScripts.Current;
        BzScripts.Preload(["richText"]);
        var md = _markdown = new Controllable<string>(Markdown, DefaultMarkdown ?? "", OnChange);
        var mode = new Controllable<RichTextMode>(Mode, DefaultMode, OnModeChange);
        var readOnly = ReadOnly;
        var placeholder = Placeholder;
        var label = AriaLabel;
        var tools = Tools;
        var extra = ToolbarExtra;
        var minHeight = MinHeight;
        var modeSwitch = ModeSwitch;
        var state = State;
        var linkOpen = new Signal<bool>(false);
        var linkUrl = new Signal<string>("");
        _synced = md.Signal.Peek() ?? "";

        void Exec(string command, string? argument = null) =>
            _handle?.Invoke("exec", new BzArgs().String(command).String(argument));

        void RequestLink(string? href)
        {
            linkUrl.Value = href ?? "";
            linkOpen.Value = true;
        }

        // The editing surface: its children belong to the script.
        var content = _content = Div(
            Attr("data-slot", "rich-text-content"),
            Attr("role", "textbox"),
            Attr("aria-multiline", "true"),
            Attr("aria-label", label),
            Attr("contenteditable", readOnly.Value ? "false" : "true"),
            Attr("autocapitalize", "sentences"),
            Attr("spellcheck", "true"),
            Attr("tabindex", "0"),
            placeholder is null ? Spread() : Attr("data-placeholder", placeholder),
            Style("min-height:" + minHeight),
            Class(ContentClasses));

        var toolbar = tools == RichTextTools.None && extra is null
            ? null
            : RichTextToolbar.Build(tools, extra, state, readOnly, Exec, linkOpen, linkUrl, RequestLink);
        var toolbarEl = toolbar is null ? null : Div(Attr("data-slot", "rich-text-toolbar"), Class("min-w-0 flex-1 max-sm:basis-full"), toolbar);

        OnMount(() =>
        {
            var args = new BzArgs().Element(content);
            if (toolbarEl is not null)
            {
                args.Element(toolbarEl);
            }
            else
            {
                args.Null();
            }

            _handle = scripts.Create("richText", "createRichText", args
                .Ref(new BzCallbacks((method, a) =>
                {
                    switch (method)
                    {
                        case "OnChange":
                        {
                            var written = BlaizioNw.Markdown.Write(MdJson.Read(a[0].AsString()));
                            _synced = written;
                            md.Set(written);
                            break;
                        }

                        case "OnState":
                            state.Read(a[0]);
                            break;
                        case "OnLinkRequest":
                            RequestLink(a[0].AsString());
                            break;
                        case "OnPasteMarkdown":
                            _handle?.Invoke("insertDoc", new BzArgs().String(MdJson.Write(BlaizioNw.Markdown.Parse(a[0].AsString()))));
                            break;
                    }
                }))
                .Object(o =>
                {
                    o.Name("readOnly").Bool(readOnly.Value);
                    o.Name("placeholder").String(placeholder);
                }));
            _synced = md.Signal.Peek() ?? "";
            _handle.Invoke("setDoc", new BzArgs().String(ToJson(_synced)));
        });
        OnCleanup(() =>
        {
            _handle?.Dispose();
            _handle = null;
        });

        // A Markdown value from outside (the app, the source view) goes to the surface; the editor's
        // own edits come back as _synced and are not sent again.
        _ = new Effect(() =>
        {
            var value = md.Value ?? "";
            if (value != _synced)
            {
                _synced = value;
                _handle?.Invoke("setDoc", new BzArgs().String(ToJson(value)));
            }
        });
        _ = new Effect(() =>
        {
            var value = readOnly.Value;
            _handle?.Invoke("setReadOnly", new BzArgs().Bool(value));
        });

        Node Source(bool split) => new BzInputText
        {
            Value = md.Signal,
            OnValueChange = v => md.Set(v),
            Rows = 10,
            ReadOnly = readOnly.Value,
            Attributes =
            [
                Attr("data-slot", "rich-text-source"),
                Attr("aria-label", label + " (Markdown)"),
                Attr("spellcheck", "false"),
                Attr("autocapitalize", "off"),
                Style("min-height:" + minHeight),
                Class(split ? SourceClasses + " md:!border-e md:!border-border" : SourceClasses),
            ],
        }.Render();

        Node Switcher()
        {
            var value = new Signal<string>(Name(mode.Signal.Peek()));
            _ = new Effect(() => value.Value = Name(mode.Value));
            Node Control(bool withSplit) => new BzSegmentedControl
            {
                Small = true,
                Label = "Editor view",
                Attributes = [Class("pointer-coarse:h-12 pointer-coarse:[&>button]:h-11 pointer-coarse:[&>button]:min-w-11 pointer-coarse:[&>button]:px-3")],
                Value = value,
                OnValueChange = v =>
                {
                    _handle?.Invoke("flush");
                    mode.Set(v switch { "source" => RichTextMode.Source, "split" => RichTextMode.Split, _ => RichTextMode.Rich });
                },
                Options = withSplit
                    ? [new Segment("rich", "Rich"), new Segment("source", "Markdown"), new Segment("split", "Split")]
                    : [new Segment("rich", "Rich"), new Segment("source", "Markdown")],
            }.Render();

            // Split needs the width of a wide screen: phones get Rich and Markdown only.
            return Div(Attr("data-slot", "rich-text-mode"), Class("ms-auto flex shrink-0 items-center"),
                Div(Class("md:hidden"), Control(false)),
                Div(Class("hidden md:block"), Control(true)));
        }

        return Div(
            Attr("data-slot", "rich-text-editor"),
            Attr("data-mode", () => Name(mode.Value)),
            Attr("data-readonly", () => readOnly.Value ? "" : null),
            Primitive.Splat(Attributes, BaseClasses),
            toolbarEl is null && !modeSwitch
                ? Spread()
                : Div(
                    Attr("data-slot", "rich-text-header"),
                    Class("sticky top-0 z-10 flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1 rounded-t-lg border-b border-border bg-background p-1"),
                    toolbarEl is null ? Div(Class("flex-1")) : Div(Class(() => mode.Value == RichTextMode.Rich ? "contents" : "hidden"), toolbarEl),
                    When(() => mode.Value != RichTextMode.Rich && toolbarEl is not null, () => Div(Class("flex-1"))),
                    modeSwitch ? Switcher() : Spread()),
            // The surface stays mounted in every mode, hidden by a wrapper, so the script keeps it.
            Div(Class(() => mode.Value == RichTextMode.Rich ? "contents" : "hidden"), content),
            When(() => mode.Value == RichTextMode.Source, () => Source(false)),
            When(() => mode.Value == RichTextMode.Split, () => Div(
                Attr("data-slot", "rich-text-split"),
                Class("grid min-w-0 grid-cols-1 md:grid-cols-2"),
                Source(true),
                Div(Attr("data-slot", "rich-text-preview"), Class("min-w-0 overflow-auto border-t border-border px-4 py-3 md:border-t-0"),
                    new BzMarkdown { Text = new Prop<string>(() => md.Value ?? "") }))));
    }

    private static string ToJson(string markdown) => MdJson.Write(BlaizioNw.Markdown.Parse(markdown));

    private static string Name(RichTextMode mode) => mode switch
    {
        RichTextMode.Source => "source",
        RichTextMode.Split => "split",
        _ => "rich",
    };
}
