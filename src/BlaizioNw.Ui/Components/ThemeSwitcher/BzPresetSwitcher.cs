// Not in upstream Blaizio as a component: upstream's theme script already swaps a preset-* class on
// <html> and remembers it (ts/theme.ts setPreset / getPreset); this is the C# side of it and a
// switcher. BlaizioNw ships two palettes: Nova (the default) and Nova Calm (preset-calm, opt-in).
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>The colour presets BlaizioNw ships, and switching between them at runtime.</summary>
public static class ThemePresets
{
    /// <summary>The default palette (no class on <c>&lt;html&gt;</c>).</summary>
    public const string Nova = "nova";

    /// <summary>The quieter palette: <c>preset-calm</c> on <c>&lt;html&gt;</c>.</summary>
    public const string Calm = "calm";

    /// <summary>The presets a <see cref="BzPresetSwitcher"/> offers by default.</summary>
    public static readonly Segment[] All = [new(Nova, "Nova"), new(Calm, "Nova Calm")];

    /// <summary>Applies a preset to the page and remembers it. Call while building, or pass the scripts.</summary>
    public static void Set(string preset, IBzScripts? scripts = null) =>
        (scripts ?? BzScripts.Current).Call("theme", "setPreset", new BzArgs().String(preset));

    /// <summary>The preset on the page (<c>nova</c> when none).</summary>
    public static async Task<string> GetAsync(IBzScripts scripts)
    {
        var answer = (await scripts.CallAsync("theme", "getPreset", new BzArgs()).ConfigureAwait(false)).AsString();
        return string.IsNullOrEmpty(answer) ? Nova : answer!;
    }
}

/// <summary>
/// Switches the page between the colour presets (Nova and Nova Calm), as a segmented control. The
/// choice is applied to <c>&lt;html&gt;</c> and remembered across visits; add the stored preset to
/// your page's pre-paint script so a reload does not flash the default.
/// </summary>
public sealed class BzPresetSwitcher : Component
{
    public Segment[] Presets { get; set; } = ThemePresets.All;

    public bool Small { get; set; } = true;

    protected override Node Build()
    {
        var scripts = BzScripts.Current;
        var value = new Signal<string>(ThemePresets.Nova);
        OnMount(() => _ = ReadAsync());

        async Task ReadAsync() => value.Value = await ThemePresets.GetAsync(scripts).ConfigureAwait(false);

        return new BzSegmentedControl
        {
            Options = Presets,
            Value = value,
            Small = Small,
            Label = "Colour preset",
            OnValueChange = preset => ThemePresets.Set(preset, scripts),
            Attributes = [Attr("data-slot", "preset-switcher"), Splat(Attributes)],
        }.Render();
    }
}
