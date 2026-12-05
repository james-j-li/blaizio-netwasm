using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Left out from upstream:
// - Languages are registered with services.AddBlaizioSyntax(syntax => ...) rather than
//   AddBlaizio(options => options.Syntax...); without it the built-in languages are used
//   (BlaizioNw.Syntax, ported from Blaizio.Syntax). A line's tokens are span nodes rather than
//   a markup string (CodeBlockSyntax.cs).

public enum CodeBlockVariant { Default, Destructive }

public enum CodeBlockSize { Default, Sm }

public enum CodeBlockLineVariant { Default, Added, Removed, Highlighted }

public enum CodeBlockCopyState { Idle, Copied, Failed }

/// <summary>What a code block shares with its parts: where its code is, and whether it wraps.</summary>
public sealed class CodeBlockContext
{
    internal CodeBlockContext(string copySource, Controllable<bool> wrap)
    {
        CopySource = copySource;
        WrapState = wrap;
    }

    /// <summary>The value of the content's <c>data-bz-copy-source</c>.</summary>
    public string CopySource { get; }

    /// <summary>The selector the copy button copies from.</summary>
    public string CopySelector => "[data-bz-copy-source=\"" + CopySource + "\"]";

    internal Controllable<bool> WrapState { get; }

    /// <summary>Whether lines wrap (tracked).</summary>
    public bool Wrap => WrapState.Value;

    /// <summary>Flips wrapping, as a user action.</summary>
    public void ToggleWrap() => WrapState.Set(!WrapState.Signal.Peek());

    internal static readonly Context<CodeBlockContext?> Context = new("BlaizioNw.Ui.CodeBlock", null);

    /// <summary>The code block above, or <see langword="null"/>. Call while building.</summary>
    public static CodeBlockContext? Current => Use(Context);
}

/// <summary>
/// The surface for code, terminal output, logs and diffs: an optional header (title and actions),
/// the content, an optional footer. <see cref="CodeBlockSize.Sm"/> tightens it for tool output in
/// a trace. <see cref="Wrap"/> wraps every content line; a <see cref="BzCodeBlockWrapButton"/> toggles it.
/// </summary>
public sealed class BzCodeBlock : Component
{
    public CodeBlockVariant Variant { get; set; } = CodeBlockVariant.Default;

    public CodeBlockSize Size { get; set; } = CodeBlockSize.Default;

    public Signal<bool>? Wrap { get; set; }

    public bool DefaultWrap { get; set; }

    public Action<bool>? OnWrapChange { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-code-block group/code-block relative flex w-full min-w-0 flex-col overflow-hidden";

    internal static string VariantClasses(CodeBlockVariant variant) => variant switch
    {
        CodeBlockVariant.Destructive => "bz-code-block-variant-destructive",
        _ => "bz-code-block-variant-default",
    };

    protected override Node Build()
    {
        var ctx = new CodeBlockContext(UseId("bz-code"), new Controllable<bool>(Wrap, DefaultWrap, OnWrapChange));
        Provide(CodeBlockContext.Context, ctx);
        return SimplePart.Render("div", "code-block", Tw.Merge(BaseClasses, VariantClasses(Variant)), Attributes, ChildContent, null,
            Attr("data-variant", BzButton.Kebab(Variant)),
            Attr("data-size", BzButton.Kebab(Size)));
    }
}

/// <summary>The row above the content: a title and the actions.</summary>
public sealed class BzCodeBlockHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "code-block-header",
            "bz-code-block-header flex min-w-0 shrink-0 items-center " +
            "*:has-[>[data-slot=code-block-title]]:min-w-0",
            Attributes, ChildContent);
}

/// <summary>The filename or label; truncates.</summary>
public sealed class BzCodeBlockTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "code-block-title",
            "bz-code-block-title min-w-0 truncate [&_svg]:pointer-events-none [&_svg]:inline-block " +
            "[&_svg]:align-middle",
            Attributes, ChildContent);
}

/// <summary>
/// The buttons. In a header they sit at its end; directly in the block they float in the top end
/// corner, shown on hover or focus (always on touch screens).
/// </summary>
public sealed class BzCodeBlockActions : Component
{
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-code-block-actions ms-auto flex shrink-0 items-center " +
        "[&:is([data-slot=code-block]>*)]:absolute [&:is([data-slot=code-block]>*)]:z-10 " +
        "[&:is([data-slot=code-block]>*)]:opacity-0 [&:is([data-slot=code-block]>*)]:transition-opacity " +
        "[&:is([data-slot=code-block]>*)]:group-hover/code-block:opacity-100 " +
        "[&:is([data-slot=code-block]>*)]:group-focus-within/code-block:opacity-100 " +
        "[&:is([data-slot=code-block]>*)]:pointer-coarse:opacity-100";

    protected override Node Build() => SimplePart.Render("div", "code-block-actions", BaseClasses, Attributes, ChildContent);
}

/// <summary>The row below the content: a Show more button, a count, a link to the full log.</summary>
public sealed class BzCodeBlockFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "code-block-footer", "bz-code-block-footer flex min-w-0 shrink-0 items-center", Attributes, ChildContent);
}

/// <summary>
/// One line of the content, for tokens or per-line variants of your own. Added and removed lines
/// get a tint and a +/− marker; markers and line numbers are generated content, never copied. An
/// empty line still holds a newline, so copying keeps blank lines.
/// </summary>
public sealed class BzCodeBlockLine : Component
{
    public CodeBlockLineVariant Variant { get; set; } = CodeBlockLineVariant.Default;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-code-block-line relative block min-h-lh after:absolute after:top-0 after:select-none " +
        "in-data-numbered:col-span-2 in-data-numbered:grid in-data-numbered:grid-cols-subgrid " +
        "in-data-numbered:[counter-increment:line] in-data-numbered:before:content-[counter(line)] " +
        "in-data-numbered:before:select-none " +
        "in-data-numbered:supports-[content:counter(line)_/_'']:before:content-[counter(line)_/_'']";

    internal static string VariantClasses(CodeBlockLineVariant variant) => variant switch
    {
        CodeBlockLineVariant.Added => "bz-code-block-line-variant-added",
        CodeBlockLineVariant.Removed => "bz-code-block-line-variant-removed",
        CodeBlockLineVariant.Highlighted => "bz-code-block-line-variant-highlighted",
        _ => "bz-code-block-line-variant-default",
    };

    protected override Node Build() => Render(Variant, ChildContent, Attributes);

    internal static Node Render(CodeBlockLineVariant variant, Content? content, Content[] attributes)
    {
        // data-bz-copy-line marks what the copy button copies; a removed diff line is skipped.
        var removed = variant == CodeBlockLineVariant.Removed;
        return Span(
            Attr("data-slot", "code-block-line"),
            Attr("data-variant", BzButton.Kebab(variant)),
            Primitive.Splat(attributes, Tw.Merge(BaseClasses, VariantClasses(variant))),
            Span(
                Attr("data-slot", "code-block-line-content"),
                removed ? Attr("data-bz-copy-skip", "") : Attr("data-bz-copy-line", ""),
                Class("min-w-0"),
                content ?? Text("\n")));
    }
}

/// <summary>
/// The scrolling <c>&lt;pre&gt;</c>. Pass the text as <see cref="Code"/> (plain, it is one text
/// node, so streaming output stays cheap) or render <see cref="BzCodeBlockLine"/> children
/// yourself. <see cref="LineNumbers"/>, <see cref="Diff"/>, <see cref="HighlightedLines"/> and
/// <c>Language="ansi"</c> split the code into lines; when the code grows, only new and changed
/// lines are rendered again. The code always reads left to right, and the content is a tab stop
/// so keyboard users can scroll it.
/// </summary>
public sealed class BzCodeBlockContent : Component
{
    public Prop<string?> Code { get; set; }

    public bool Wrap { get; set; }

    public bool LineNumbers { get; set; }

    public int StartLine { get; set; } = 1;

    public IEnumerable<int>? HighlightedLines { get; set; }

    /// <summary>Reads a leading <c>+</c>, <c>-</c> or space on each line as a diff marker.</summary>
    public bool Diff { get; set; }

    /// <summary>
    /// A language to highlight: one of <see cref="SyntaxText.Languages"/> or an alias
    /// (<c>csharp</c> or <c>cs</c>, <c>ts</c>, <c>sh</c>, ...), or one the app registers with
    /// <see cref="SyntaxServices.AddBlaizioSyntax"/>. <c>"ansi"</c> draws terminal colours. Any
    /// other value is published as <c>data-language</c> only and the code renders as plain text.
    /// </summary>
    public string? Language { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-code-block-content min-h-0 min-w-0 overflow-auto scrollbar-thin scroll-fade-x text-start font-mono " +
        "outline-none data-wrap:scroll-fade-y data-wrap:wrap-break-word data-wrap:whitespace-pre-wrap";

    // The token colours, only on content that has tokens to colour.
    private const string SyntaxClasses = "bz-code-block-syntax";

    internal sealed class Line(string text, CodeBlockLineVariant variant, SyntaxLine? source)
    {
        public string Text { get; } = text;

        public CodeBlockLineVariant Variant { get; } = variant;

        public SyntaxLine? Source { get; } = source;
    }

    protected override Node Build()
    {
        var block = CodeBlockContext.Current;
        var code = Code;
        var wrap = Wrap;
        var ansi = string.Equals(Language, "ansi", StringComparison.OrdinalIgnoreCase);
        var highlighted = HighlightedLines is null ? null : new HashSet<int>(HighlightedLines);
        // The app's languages (built in, plus any added with AddBlaizioSyntax).
        var options = CodeBlockSyntax.Current;
        var language = ansi ? null : options.GetLanguageName(Language);
        var document = language is null ? null : new SyntaxDocument(language, options);
        var split = LineNumbers || Diff || ansi || document is not null || highlighted is { Count: > 0 };
        var (diff, startLine) = (Diff, StartLine);
        var child = ChildContent;

        // Lines are kept from one value of the code to the next, so an unchanged line keeps its
        // object, and Each keeps its row: only new and changed lines render again.
        IReadOnlyList<Line> previous = Array.Empty<Line>();
        IReadOnlyList<Line> Lines()
        {
            var text = (code.Value ?? "").Replace("\r\n", "\n");
            if (text.EndsWith("\n", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 1);
            }

            var raw = text.Split('\n');
            var variants = new CodeBlockLineVariant[raw.Length];
            for (var i = 0; i < raw.Length; i++)
            {
                var line = raw[i];
                var variant = CodeBlockLineVariant.Default;
                if (diff && line.Length > 0)
                {
                    (variant, line) = line[0] switch
                    {
                        '+' => (CodeBlockLineVariant.Added, line.Substring(1)),
                        '-' => (CodeBlockLineVariant.Removed, line.Substring(1)),
                        ' ' => (CodeBlockLineVariant.Default, line.Substring(1)),
                        _ => (variant, line),
                    };
                }

                if (variant == CodeBlockLineVariant.Default && highlighted?.Contains(startLine + i) == true)
                {
                    variant = CodeBlockLineVariant.Highlighted;
                }

                (raw[i], variants[i]) = (line, variant);
            }

            // A diff's lines are highlighted after their markers, as one stretch of code. The
            // document re-tokenizes only from the first changed line, and an unchanged line keeps
            // its SyntaxLine.
            var tokens = document?.Update(raw);
            var lines = new Line[raw.Length];
            for (var i = 0; i < raw.Length; i++)
            {
                var source = tokens?[i];
                var old = i < previous.Count ? previous[i] : null;
                var unchanged = old is not null && old.Variant == variants[i]
                    && (source is not null ? ReferenceEquals(old.Source, source) : old.Source is null && old.Text == raw[i]);
                lines[i] = unchanged ? old! : new Line(raw[i], variants[i], source);
            }

            previous = lines;
            return lines;
        }

        Content Body()
        {
            if (child is not null && code.Value is null)
            {
                return child;
            }

            if (!split)
            {
                return Text(() => code.Value ?? "");
            }

            // Keyed by position; a row whose line object is the same is kept as it is.
            return Each(() => Lines().Select((l, i) => (Index: i, Line: l)).ToArray(), t => t.Index, t => BzCodeBlockLine.Render(t.Line.Variant, LineContent(t.Line.Text, ansi, t.Line.Source), []));
        }

        // No whitespace between <code> and its content: inside a <pre> every character renders.
        return Pre(
            Attr("data-slot", "code-block-content"),
            Attr("data-not-typeset", ""),
            Language is null ? Spread() : Attr("data-language", Language.ToLowerInvariant()),
            Attr("dir", "ltr"),
            Attr("tabindex", "0"),
            Attr("data-wrap", () => wrap || block?.Wrap == true ? "" : null),
            LineNumbers ? Attr("data-numbered", "") : Spread(),
            LineNumbers ? Style("counter-reset: line " + (startLine - 1).ToString(System.Globalization.CultureInfo.InvariantCulture)) : Spread(),
            Primitive.Splat(Attributes, document is null ? BaseClasses : BaseClasses + " " + SyntaxClasses),
            Html.Code(
                Attr("data-slot", "code-block-code"),
                block is null ? Spread() : Attr("data-bz-copy-source", block.CopySource),
                Class("grid min-h-lh min-w-max content-start in-data-numbered:grid-cols-[auto_1fr] in-data-wrap:min-w-0"),
                Body()));
    }

    // What renders inside one line; null for an empty line (the line then holds just its newline).
    private static Content? LineContent(string text, bool ansi, SyntaxLine? tokens)
    {
        if (tokens is not null)
        {
            return CodeBlockSyntax.Render(tokens);
        }

        if (!ansi)
        {
            return text.Length == 0 ? (Content?)null : Text(text);
        }

        var runs = AnsiText.ParseLine(text);
        if (runs.Count == 0)
        {
            return null;
        }

        var parts = new Content[runs.Count];
        for (var i = 0; i < runs.Count; i++)
        {
            var (classes, style) = CodeBlockAnsi.Render(runs[i].Style);
            parts[i] = classes is null && style is null
                ? Text(runs[i].Text)
                : Span(classes is null ? Spread() : Class(classes), style is null ? Spread() : Style(style), Text(runs[i].Text));
        }

        return Spread(parts);
    }
}

/// <summary>
/// Copies the block's code as shown (without line numbers, diff markers or removed lines), or
/// <see cref="Value"/>. For two seconds the icon shows the outcome (a check, or an alert when the
/// clipboard refused), and a polite status region says it. A tooltip names the button on hover
/// and keyboard focus; a press closes it, since the outcome shows on the button itself.
/// </summary>
public sealed class BzCodeBlockCopyButton : Component
{
    public string? Value { get; set; }

    public string AriaLabel { get; set; } = "Copy";

    public string CopiedLabel { get; set; } = "Copied";

    public string FailedLabel { get; set; } = "Copy failed";

    public Action<bool>? OnCopied { get; set; }

    /// <summary>Shows <see cref="AriaLabel"/> in a tooltip on hover and keyboard focus. Turn it off for a button with visible text.</summary>
    public bool Tooltip { get; set; } = true;

    public Icon Icon { get; set; } = BzGlyphs.Copy;

    public Icon CopiedIcon { get; set; } = BzGlyphs.Check;

    public Icon FailedIcon { get; set; } = BzGlyphs.AlertCircle;

    public ButtonVariant Variant { get; set; } = ButtonVariant.Ghost;

    public ButtonSize Size { get; set; } = ButtonSize.IconXs;

    /// <summary>Replaces the icon; receives the state, so a text button can read "Copied".</summary>
    public Slot<CodeBlockCopyState>? ChildContent { get; set; }

    protected override Node Build()
    {
        var block = CodeBlockContext.Current;
        var (variant, size, child) = (Variant, Size, ChildContent);
        var (icon, copiedIcon, failedIcon) = (Icon, CopiedIcon, FailedIcon);
        var (tooltip, label) = (Tooltip, AriaLabel);
        return new BaseCopyButton
        {
            Value = Value,
            From = Value is null ? block?.CopySelector : null,
            AriaLabel = AriaLabel,
            CopiedLabel = CopiedLabel,
            FailedLabel = FailedLabel,
            OnCopied = OnCopied,
            Attributes = [Attr("data-slot", "code-block-copy-button"), Splat(Attributes)],
            RenderAs = new Slot<BzRenderProps>(p =>
            {
                var state = BaseCopyButton.CurrentState;
                CodeBlockCopyState State() => state?.Value switch
                {
                    true => CodeBlockCopyState.Copied,
                    false => CodeBlockCopyState.Failed,
                    _ => CodeBlockCopyState.Idle,
                };
                BzButton Button(Content attributes) => new BzButton
                {
                    Variant = variant,
                    Size = size,
                    Attributes = [Class("bz-code-block-copy-button"), attributes],
                    ChildContent = new Slot(() => Each(() => new[] { State() }, s => s, s => child is not null
                        ? Contents.Of([], new Slot(() => child.With(s)))
                        : new BzIcon { Icon = s switch { CodeBlockCopyState.Copied => copiedIcon, CodeBlockCopyState.Failed => failedIcon, _ => icon } }.Render())),
                };

                // The copy attributes pass through the trigger, so data-bz-copy* stay on the button itself.
                return tooltip
                    ? CodeBlockTooltip.Around(Splat(p.Attributes), Button, () => label)
                    : (Content)Button(Splat(p.Attributes));
            }),
        }.Render();
    }
}

/// <summary>
/// Toggles line wrapping for its block, pressed (<c>aria-pressed</c>) while the block wraps. Bind
/// the block's <see cref="BzCodeBlock.Wrap"/> to keep or seed the state yourself. A tooltip names it
/// on hover and keyboard focus and follows the state: <see cref="AriaLabel"/>, then
/// <see cref="UnwrapLabel"/> while the block wraps.
/// </summary>
public sealed class BzCodeBlockWrapButton : Component
{
    public string AriaLabel { get; set; } = "Wrap lines";

    /// <summary>The tooltip while the block wraps; the accessible name stays <see cref="AriaLabel"/>.</summary>
    public string UnwrapLabel { get; set; } = "Stop wrapping lines";

    public bool Tooltip { get; set; } = true;

    public Icon Icon { get; set; } = BzGlyphs.TextWrap;

    public ButtonVariant Variant { get; set; } = ButtonVariant.Ghost;

    public ButtonSize Size { get; set; } = ButtonSize.IconXs;

    /// <summary>Replaces the icon; receives whether the block wraps.</summary>
    public Slot<bool>? ChildContent { get; set; }

    protected override Node Build()
    {
        var block = CodeBlockContext.Current;
        var (icon, child, variant, size) = (Icon, ChildContent, Variant, Size);
        var (label, unwrap) = (AriaLabel, UnwrapLabel);
        var own = Spread(
            Class("bz-code-block-wrap-button"),
            Attr("data-slot", "code-block-wrap-button"),
            Attr("aria-label", label),
            Attr("aria-pressed", () => Primitive.Aria(block?.Wrap == true)),
            Splat(Attributes));

        BzButton Button(Content attributes) => new BzButton
        {
            Variant = variant,
            Size = size,
            OnClick = () => block?.ToggleWrap(),
            Attributes = [attributes],
            ChildContent = child is not null
                ? new Slot(() => Each(() => new[] { block?.Wrap == true }, w => w, w => Contents.Of([], new Slot(() => child.With(w)))))
                : new Slot(() => new BzIcon { Icon = icon }),
        };

        return Tooltip
            ? CodeBlockTooltip.Around(own, Button, () => block?.Wrap == true ? unwrap : label).Render()
            : Button(own).Render();
    }
}

/// <summary>Terminal colours as theme classes: named colours follow the theme, exact ones are inline styles.</summary>
internal static class CodeBlockAnsi
{
    // Each class string is a whole literal so Tailwind's scanner sees it. Index = ANSI colour 0-7.
    private static readonly string[] TextClasses =
    [
        "text-muted-foreground",
        "text-destructive",
        "text-[color:color-mix(in_oklab,var(--success),black_20%)] dark:text-success",
        "text-[color:color-mix(in_oklab,var(--warning),black_20%)] dark:text-warning",
        "text-[color:color-mix(in_oklab,var(--info),black_20%)] dark:text-info",
        "text-[color:color-mix(in_oklab,color-mix(in_oklch,var(--destructive),var(--info)),black_15%)] dark:text-[color:color-mix(in_oklch,var(--destructive),var(--info))]",
        "text-[color:color-mix(in_oklab,color-mix(in_oklch,var(--success),var(--info)),black_20%)] dark:text-[color:color-mix(in_oklch,var(--success),var(--info))]",
        "text-foreground",
    ];

    private static readonly string[] BackgroundClasses =
    [
        "bg-foreground/10",
        "bg-destructive/15",
        "bg-success/15",
        "bg-warning/20",
        "bg-info/15",
        "bg-[color-mix(in_oklch,var(--destructive),var(--info))]/15",
        "bg-[color-mix(in_oklch,var(--success),var(--info))]/15",
        "bg-foreground/15",
    ];

    // Inverse video turns the text colour into a fill (how test runners draw PASS / FAIL badges).
    private static readonly string[] InverseClasses =
    [
        "bg-muted-foreground text-background",
        "bg-destructive text-destructive-foreground",
        "bg-success text-success-foreground",
        "bg-warning text-warning-foreground",
        "bg-info text-info-foreground",
        "bg-[color-mix(in_oklch,var(--destructive),var(--info))] text-background",
        "bg-[color-mix(in_oklch,var(--success),var(--info))] text-background",
        "bg-foreground text-background",
    ];

    public static (string? Classes, string? Style) Render(AnsiStyle style)
    {
        if (style.IsDefault)
        {
            return (null, null);
        }

        var classes = new List<string>(4);
        var css = new List<string>(2);
        var (foreground, background) = (style.Foreground, style.Background);
        if ((style.Decoration & AnsiDecoration.Inverse) != 0)
        {
            switch (foreground)
            {
                case null: classes.Add("bg-foreground text-background"); break;
                case { IsNamed: true } named: classes.Add(InverseClasses[named.Index % 8]); break;
                case { } exact:
                    css.Add("background-color: " + exact.ToCss());
                    classes.Add("text-background");
                    break;
            }
        }
        else
        {
            switch (foreground)
            {
                case { IsNamed: true } named: classes.Add(TextClasses[named.Index % 8]); break;
                case { } exact: css.Add("color: " + exact.ToCss()); break;
            }

            switch (background)
            {
                case { IsNamed: true } named: classes.Add(BackgroundClasses[named.Index % 8]); break;
                case { } exact: css.Add("background-color: " + exact.ToCss()); break;
            }
        }

        if ((style.Decoration & AnsiDecoration.Bold) != 0) classes.Add("font-bold");
        if ((style.Decoration & AnsiDecoration.Dim) != 0) classes.Add("opacity-70");
        if ((style.Decoration & AnsiDecoration.Italic) != 0) classes.Add("italic");
        if ((style.Decoration & AnsiDecoration.Underline) != 0) classes.Add("underline");
        if ((style.Decoration & AnsiDecoration.Strikethrough) != 0) classes.Add("line-through");
        return (classes.Count == 0 ? null : string.Join(" ", classes), css.Count == 0 ? null : string.Join("; ", css));
    }
}

/// <summary>The tooltip the copy and wrap buttons put around themselves.</summary>
internal static class CodeBlockTooltip
{
    public static BzTooltip Around(Content attributes, Func<Content, BzButton> button, Func<string> text) => new BzTooltip
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzTooltipTrigger
            {
                Attributes = [attributes],
                RenderAs = new Slot<BzRenderProps>(t => button(Splat(t.Attributes))),
            },
            new BzTooltipContent { ChildContent = new Slot(() => new Content[] { Text(text), new BzTooltipArrow() }) },
        }),
    };
}
