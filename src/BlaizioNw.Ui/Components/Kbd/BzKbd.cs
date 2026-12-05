using System;
using System.Linq;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Left out from upstream: the platform probe (hotkeys.getPlatform) that switches the label to
// macOS glyphs (⌘⇧K). The script bridge has no way to return a value to C#, so the label keeps
// the text convention (Ctrl+Shift+K) on every platform; set Platform to "mac" to get the glyphs.
// The hotkey itself still follows the real platform: "mod" is matched by the script.

/// <summary>
/// A keyboard-key chip. With <see cref="Key"/> (<c>"mod+k"</c>) it renders the combo's label and,
/// with <see cref="OnTrigger"/>, binds it as a page-wide hotkey (ts/hotkeys.ts), so the chip is
/// live documentation. Explicit <see cref="ChildContent"/> wins over the label.
/// Group several in a <see cref="BzKbdGroup"/>.
/// </summary>
public sealed class BzKbd : Component
{
    /// <summary>The label convention: <c>"windows"</c> (Ctrl+K), <c>"linux"</c>, or <c>"mac"</c> (⌘K).</summary>
    public static string Platform { get; set; } = "windows";

    /// <summary>A key combo (<c>"mod+k"</c>, <c>"shift+?"</c>).</summary>
    public string? Key { get; set; }

    /// <summary>Raised when <see cref="Key"/> is pressed anywhere on the page.</summary>
    public Action? OnTrigger { get; set; }

    /// <summary>Swallow the browser's default for the combo. On unless set.</summary>
    public bool PreventDefault { get; set; } = true;

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var key = Key;
        var onTrigger = OnTrigger;
        if (key is not null && onTrigger is not null)
        {
            var scripts = BzScripts.Current;
            IBzScriptHandle? handle = null;
            var preventDefault = PreventDefault;
            OnMount(() => handle = scripts.Create("hotkeys", "createHotkey", new BzArgs()
                .String(key)
                .Ref(new BzCallbacks((method, _) =>
                {
                    if (method == "OnHotkey")
                    {
                        onTrigger();
                    }
                }))
                .Bool(preventDefault)
                .Bool(false)
                .Bool(true)));
            OnCleanup(() => handle?.Dispose());
        }

        Slot? body = ChildContent ?? (key is null ? null : new Slot(() => FormatCombo(key, Platform)));
        return SimplePart.Render("kbd", "kbd", "bz-kbd pointer-events-none inline-flex items-center justify-center select-none", Attributes, body, null,
            key is null ? Spread() : Attr("title", key));
    }

    internal static string FormatCombo(string combo, string platform)
    {
        var parts = combo
            .Split('+')
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .Select(p => FormatPart(p.ToLowerInvariant(), platform));
        // macOS runs glyphs together (⌘⇧K); text platforms join with "+" (Ctrl+Shift+K).
        return platform == "mac" ? string.Concat(parts) : string.Join("+", parts);
    }

    private static string FormatPart(string part, string platform) => part switch
    {
        "mod" => platform == "mac" ? "⌘" : "Ctrl",
        "meta" or "cmd" or "win" or "super" => platform switch
        {
            "mac" => "⌘",
            "windows" => "Win",
            _ => "Super",
        },
        "ctrl" or "control" => platform == "mac" ? "⌃" : "Ctrl",
        "alt" or "option" => platform == "mac" ? "⌥" : "Alt",
        "shift" => platform == "mac" ? "⇧" : "Shift",
        "enter" or "return" => "Enter",
        "esc" or "escape" => "Esc",
        "space" => "Space",
        "tab" => "Tab",
        "backspace" => "⌫",
        "up" or "arrowup" => "↑",
        "down" or "arrowdown" => "↓",
        "left" or "arrowleft" => "←",
        "right" or "arrowright" => "→",
        _ => part.Length == 1
            ? part.ToUpperInvariant()
            : char.ToUpperInvariant(part[0]) + part.Substring(1),
    };
}

/// <summary>A row of key chips (itself a <c>&lt;kbd&gt;</c>).</summary>
public sealed class BzKbdGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("kbd", "kbd-group", "bz-kbd-group inline-flex items-center", Attributes, ChildContent);
}
