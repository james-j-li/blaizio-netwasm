// New here (not in upstream Blaizio).
using System;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>What the editor shows: formatted text, the Markdown source, or both side by side.</summary>
public enum RichTextMode { Rich, Source, Split }

/// <summary>The toolbar's controls. Combine them; <see cref="Default"/> is everything but tables.</summary>
[Flags]
public enum RichTextTools
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Strike = 4,
    Code = 8,
    Headings = 16,
    BulletList = 32,
    OrderedList = 64,
    TaskList = 128,
    Quote = 256,
    CodeBlock = 512,
    Link = 1024,
    Table = 2048,
    Rule = 4096,
    History = 8192,
    Lists = BulletList | OrderedList | TaskList,
    Inline = Bold | Italic | Strike | Code | Link,
    Default = Inline | Headings | Lists | Quote | CodeBlock | Rule | History,
    All = Default | Table,
}

/// <summary>A formatting command for <see cref="BzRichTextEditor.Exec"/>.</summary>
public enum RichTextCommand
{
    Bold,
    Italic,
    Strike,
    Code,
    /// <summary>Links the selection to the argument (a URL); an empty argument removes the link.</summary>
    Link,
    Unlink,
    Heading1,
    Heading2,
    Heading3,
    Paragraph,
    BulletList,
    OrderedList,
    TaskList,
    Quote,
    CodeBlock,
    Table,
    Rule,
    Indent,
    Outdent,
    Undo,
    Redo,
}

/// <summary>
/// Where the caret is, as the editor reports it (tracked): which marks and block apply, the link under
/// the caret, and whether undo and redo can run. A custom toolbar reads it from
/// <see cref="BzRichTextEditor.State"/>.
/// </summary>
public sealed class RichTextState
{
    public Signal<bool> Bold { get; } = new(false);

    public Signal<bool> Italic { get; } = new(false);

    public Signal<bool> Strike { get; } = new(false);

    public Signal<bool> Code { get; } = new(false);

    /// <summary>The block at the caret: <c>p</c>, <c>h1</c>-<c>h6</c>, <c>ul</c>, <c>ol</c>, <c>task</c>, <c>quote</c> or <c>pre</c>.</summary>
    public Signal<string> Block { get; } = new("p");

    /// <summary>The URL of the link at the caret, or null.</summary>
    public Signal<string?> Link { get; } = new(null);

    public Signal<bool> CanUndo { get; } = new(false);

    public Signal<bool> CanRedo { get; } = new(false);

    internal void Read(BzJsonValue s)
    {
        Bold.Value = s["bold"].AsBool();
        Italic.Value = s["italic"].AsBool();
        Strike.Value = s["strike"].AsBool();
        Code.Value = s["code"].AsBool();
        Block.Value = s["block"].AsString() ?? "p";
        Link.Value = s["link"].AsString();
        CanUndo.Value = s["canUndo"].AsBool();
        CanRedo.Value = s["canRedo"].AsBool();
    }

    internal static string Name(RichTextCommand command) => command switch
    {
        RichTextCommand.Bold => "bold",
        RichTextCommand.Italic => "italic",
        RichTextCommand.Strike => "strike",
        RichTextCommand.Code => "code",
        RichTextCommand.Link => "link",
        RichTextCommand.Unlink => "unlink",
        RichTextCommand.Heading1 => "h1",
        RichTextCommand.Heading2 => "h2",
        RichTextCommand.Heading3 => "h3",
        RichTextCommand.Paragraph => "p",
        RichTextCommand.BulletList => "ul",
        RichTextCommand.OrderedList => "ol",
        RichTextCommand.TaskList => "task",
        RichTextCommand.Quote => "quote",
        RichTextCommand.CodeBlock => "codeblock",
        RichTextCommand.Table => "table",
        RichTextCommand.Rule => "rule",
        RichTextCommand.Indent => "indent",
        RichTextCommand.Outdent => "outdent",
        RichTextCommand.Undo => "undo",
        RichTextCommand.Redo => "redo",
        _ => "",
    };
}
