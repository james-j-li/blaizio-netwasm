using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Left out from upstream: the markup string (upstream renders a line as raw HTML through
// AddMarkupContent); here each token is a span node built directly, so nothing is escaped by hand.
// The DOM is the same: plain runs are text, every other run a <span data-token="...">.

/// <summary>
/// Renders tokenized lines (<see cref="SyntaxText"/>) for <c>BzCodeBlockContent Language="..."</c>:
/// every run that is not plain text becomes a span whose <c>data-token</c> names its kind
/// (<c>keyword</c>, <c>string</c>, <c>type</c>, ...). The colours are not in the spans - the
/// content's <c>bz-code-block-syntax</c> class colours each <c>data-token</c> from the theme.
/// </summary>
internal static class CodeBlockSyntax
{
    /// <summary>The languages used without <see cref="SyntaxServices.AddBlaizioSyntax"/>: the built-in ones.</summary>
    internal static readonly SyntaxOptions Default = new();

    /// <summary>The app's languages: the registered <see cref="SyntaxOptions"/>, else the built-in ones.</summary>
    public static SyntaxOptions Current => TryInject<SyntaxOptions>(out var s) ? s : Default;

    /// <summary>One line's runs; null for a line with nothing in it.</summary>
    public static Content? Render(SyntaxLine line)
    {
        var runs = line.Runs;
        if (runs.Count == 0)
        {
            return null;
        }

        var parts = new Content[runs.Count];
        for (var i = 0; i < runs.Count; i++)
        {
            parts[i] = Token(runs[i].Kind) is { } token
                ? Span(Attr("data-token", token), Text(runs[i].Text))
                : Text(runs[i].Text);
        }

        return Spread(parts);
    }

    // The data-token value of a kind; null for plain text.
    internal static string? Token(SyntaxKind kind) => kind switch
    {
        SyntaxKind.Comment => "comment",
        SyntaxKind.Keyword => "keyword",
        SyntaxKind.String => "string",
        SyntaxKind.Escape => "escape",
        SyntaxKind.Number => "number",
        SyntaxKind.Constant => "constant",
        SyntaxKind.Type => "type",
        SyntaxKind.Function => "function",
        SyntaxKind.Property => "property",
        SyntaxKind.Attribute => "attribute",
        SyntaxKind.Tag => "tag",
        SyntaxKind.Variable => "variable",
        SyntaxKind.Meta => "meta",
        SyntaxKind.Inserted => "inserted",
        SyntaxKind.Deleted => "deleted",
        SyntaxKind.Heading => "heading",
        SyntaxKind.Emphasis => "emphasis",
        SyntaxKind.Strong => "strong",
        SyntaxKind.Link => "link",
        _ => null,
    };
}

public static class SyntaxServices
{
    /// <summary>
    /// Registers the languages <see cref="BzCodeBlockContent"/> highlights: the built-in ones plus
    /// whatever <paramref name="configure"/> adds (<c>syntax.Add(SyntaxLanguages.Python)</c>, an
    /// alias, a grammar of the app's own). Without it, the built-in languages are used.
    /// </summary>
    public static Services AddBlaizioSyntax(this Services services, Action<SyntaxOptions> configure)
    {
        var options = new SyntaxOptions();
        configure(options);
        return services.Add(options);
    }
}
