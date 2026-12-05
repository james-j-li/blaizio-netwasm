using System;
using System.Linq;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// As upstream, a chip with a Key and no content asks the script for the platform once mounted
// (hotkeys.getPlatform) and relabels itself (Ctrl+K becomes ⌘K on a Mac). The answer is kept, so
// chips built later label themselves right from the first paint.

/// <summary>
/// A keyboard-key chip. With <see cref="Key"/> (<c>"mod+k"</c>) it renders the combo's label and,
/// with <see cref="OnTrigger"/>, binds it as a page-wide hotkey (ts/hotkeys.ts), so the chip is
/// live documentation. Explicit <see cref="ChildContent"/> wins over the label.
/// Group several in a <see cref="BzKbdGroup"/>.
/// </summary>
public sealed class BzKbd : Component
{
    // The last answer and who gave it: one IBzScripts per app, so this is the page's platform.
    private static IBzScripts? _detectedBy;
    private static string? _detected;

    /// <summary>
    /// Forces a label convention for every chip: <c>"windows"</c> (Ctrl+K), <c>"linux"</c>, or
    /// <c>"mac"</c> (⌘K). <see langword="null"/> (the default) follows the browser's platform, read
    /// from the script once a chip is mounted; until then, and without scripts, the Windows labels.
    /// </summary>
    public static string? Platform { get; set; }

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

        Slot? body = ChildContent;
        if (body is null && key is not null)
        {
            var scripts = BzScripts.Current;
            var platform = new Signal<string>(Platform ?? (ReferenceEquals(_detectedBy, scripts) ? _detected : null) ?? "windows");
            if (Platform is null && !ReferenceEquals(_detectedBy, scripts))
            {
                OnMount(() => _ = DetectAsync(scripts, platform));
            }

            body = new Slot(() => Text(() => FormatCombo(key, platform.Value)));
        }

        return SimplePart.Render("kbd", "kbd", "bz-kbd pointer-events-none inline-flex items-center justify-center select-none", Attributes, body, null,
            key is null ? Spread() : Attr("title", key));
    }

    private static async Task DetectAsync(IBzScripts scripts, Signal<string> platform)
    {
        var answer = (await scripts.CallAsync("hotkeys", "getPlatform", new BzArgs()).ConfigureAwait(false)).AsString();
        if (answer is "mac" or "windows" or "linux")
        {
            (_detectedBy, _detected) = (scripts, answer);
            platform.Value = answer;
        }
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
