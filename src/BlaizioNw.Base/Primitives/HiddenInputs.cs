using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// What a control that keeps its state in C# contributes to a plain HTML form post (upstream's
/// <c>BaseHiddenInput</c>): one <c>&lt;input type="hidden"&gt;</c> per value under the control's
/// name. Nothing for a disabled control, and nothing for a value that is absent, as a browser does
/// for an unchecked native checkbox.
/// </summary>
public static class HiddenInputs
{
    /// <summary>The inputs, following <paramref name="values"/> and <paramref name="disabled"/>. Nothing at all without a name.</summary>
    public static Content Render(string? name, Func<IReadOnlyList<string>> values, Func<bool> disabled)
    {
        if (string.IsNullOrEmpty(name))
        {
            return Spread();
        }

        return Each(
            () =>
            {
                if (disabled())
                {
                    return Array.Empty<(int, string)>();
                }

                var list = values();
                var rows = new (int, string)[list.Count];
                for (var i = 0; i < rows.Length; i++)
                {
                    rows[i] = (i, list[i]);
                }

                return rows;
            },
            row => row.Item1,
            row => Input(Type("hidden"), Attr("name", name!), Attr("value", row.Item2)));
    }

    /// <summary>One value, or none while <paramref name="value"/> returns <see langword="null"/>.</summary>
    public static Content Render(string? name, Func<string?> value, Func<bool> disabled) =>
        Render(name, () => value() is { } v ? new[] { v } : Array.Empty<string>(), disabled);
}
