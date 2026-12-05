using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum IconKind
{
    Outline,
    Filled,
}

/// <summary>An icon: its SVG body (the elements inside <c>&lt;svg&gt;</c>), its paint and its grid.</summary>
public readonly record struct Icon(string Body, IconKind Kind, string ViewBox = "0 0 24 24", float StrokeWidth = 2f);

/// <summary>
/// Renders an <see cref="Icon"/> as inline SVG that inherits its colour (<c>currentColor</c>). Size it
/// with a class (<c>size-4</c>). Decorative (<c>aria-hidden</c>) unless it has a <see cref="Title"/>.
/// </summary>
public sealed class BzIcon : Component
{
    public Icon Icon { get; set; }

    public string? Title { get; set; }

    protected override Node Build()
    {
        var icon = Icon;
        var outline = icon.Kind == IconKind.Outline;
        var children = new List<Content>
        {
            Attr("xmlns", "http://www.w3.org/2000/svg"),
            Attr("width", "24"),
            Attr("height", "24"),
            Attr("viewBox", icon.ViewBox),
            Attr("fill", outline ? "none" : "currentColor"),
            Attr("stroke", outline ? "currentColor" : "none"),
            Attr("stroke-width", icon.StrokeWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("stroke-linecap", "round"),
            Attr("stroke-linejoin", "round"),
            Attr("focusable", "false"),
            Title is null ? Attr("aria-hidden", "true") : Attr("role", "img"),
            Splat(Attributes),
        };
        if (Title is not null)
        {
            children.Add(SvgEl("title", Text(Title)));
        }

        if (!string.IsNullOrEmpty(icon.Body))
        {
            children.AddRange(SvgBody.Parse(icon.Body));
        }

        return SvgEl("svg", children.ToArray());
    }
}

/// <summary>
/// Turns an icon body (<c>&lt;path d="..." /&gt;&lt;circle cx="12" ... /&gt;</c>) into SVG elements.
/// Icon sets are flat lists of shapes with literal attributes, so this reads only that: tags and
/// attributes, self-closing or with shape children; no text, no entities.
/// </summary>
internal static class SvgBody
{
    // Elements belong to one parent, so every icon instance gets its own; the bodies are a few
    // dozen characters, so parsing each time costs less than keeping a tree to clone.
    public static Content[] Parse(string body)
    {
        var nodes = new List<Content>();
        var i = 0;
        ParseChildren(body, ref i, nodes);
        return nodes.ToArray();
    }

    private static void ParseChildren(string s, ref int i, List<Content> into)
    {
        while (i < s.Length)
        {
            var lt = s.IndexOf('<', i);
            if (lt < 0)
            {
                i = s.Length;
                return;
            }

            i = lt + 1;
            if (i < s.Length && s[i] == '/')
            {
                // </closing>
                var gt = s.IndexOf('>', i);
                i = gt < 0 ? s.Length : gt + 1;
                return;
            }

            var nameStart = i;
            while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] != '/' && s[i] != '>')
            {
                i++;
            }

            var tag = s.Substring(nameStart, i - nameStart);
            var parts = new List<Content>();
            var selfClosing = false;
            while (i < s.Length)
            {
                while (i < s.Length && char.IsWhiteSpace(s[i]))
                {
                    i++;
                }

                if (s[i] == '/')
                {
                    selfClosing = true;
                    i = s.IndexOf('>', i) + 1;
                    break;
                }

                if (s[i] == '>')
                {
                    i++;
                    break;
                }

                var an = i;
                while (i < s.Length && s[i] != '=' && !char.IsWhiteSpace(s[i]) && s[i] != '>' && s[i] != '/')
                {
                    i++;
                }

                var name = s.Substring(an, i - an);
                if (i < s.Length && s[i] == '=')
                {
                    i++;
                    var q = s[i];
                    var end = s.IndexOf(q, i + 1);
                    parts.Add(Attr(name, s.Substring(i + 1, end - i - 1)));
                    i = end + 1;
                }
            }

            if (!selfClosing)
            {
                ParseChildren(s, ref i, parts);
            }

            into.Add(SvgEl(tag, parts.ToArray()));
        }
    }
}
