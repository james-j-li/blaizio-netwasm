// Port of upstream's IThemeService/ThemeService (Blaizio.Base) as used by the theme switchers:
// the persisted preference (light / dark / system) over ts/theme.ts. Left out: style, preset,
// direction, chart, radius and font switching. The first reading comes from BrowserState, which
// BlaizioNw.Browser fills in when it loads (a script cannot answer synchronously through
// IBzScripts); without it (tests, prerendering) the theme is unknown until the first change.
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw;

/// <summary>
/// The page's colour theme: the persisted preference and what it resolves to on screen. Every
/// switcher reads these signals, so a theme set anywhere - another switcher, <see cref="SetTheme"/>
/// from app code, the OS flipping while on <c>system</c> - shows everywhere at once.
/// </summary>
public sealed class ThemeService
{
    private static readonly RenderLocal<ThemeService> SharedLocal = new(() => new ThemeService());

    /// <summary>
    /// The service used when none is registered: one per app in the browser, one per render on a
    /// server (its signals belong to one render).
    /// </summary>
    public static ThemeService Shared => SharedLocal.Value;

    private IBzScripts? _scripts;
    private IBzScriptHandle? _watch;

    /// <summary>
    /// Reads <c>[preference, resolved]</c> from the browser synchronously. Set by BlaizioNw.Browser;
    /// <see langword="null"/> where there is no browser.
    /// </summary>
    public static Func<string[]?>? BrowserState { get; set; }

    /// <summary>The persisted preference: <c>light</c>, <c>dark</c> or <c>system</c>; <see langword="null"/> until known (tracked).</summary>
    public Signal<string?> Theme { get; } = new(null);

    /// <summary>What is on screen: <c>light</c> or <c>dark</c>; <see langword="null"/> until known (tracked).</summary>
    public Signal<string?> Resolved { get; } = new(null);

    /// <summary>The registered service, or <see cref="Shared"/>. Call while building.</summary>
    public static ThemeService Current => Html.TryInject<ThemeService>(out var s) ? s : Shared;

    /// <summary>Starts following the browser's theme (once). Call while building; it attaches on mount.</summary>
    public void Follow()
    {
        var scripts = BzScripts.Current;
        Html.OnMount(() =>
        {
            if (_watch is not null || ReferenceEquals(scripts, BzScripts.None))
            {
                return;
            }

            _scripts = scripts;
            _watch = scripts.Create("theme", "watchTheme", new BzArgs().Ref(new BzCallbacks((method, args) =>
            {
                if (method == "OnThemeChangedAsync")
                {
                    Set(args[0].AsString(), args[1].AsString());
                }
            })));
            if (BrowserState?.Invoke() is { Length: 2 } state)
            {
                Set(state[0], state[1]);
            }
        });
    }

    /// <summary>Applies and persists a preference (<c>light</c>, <c>dark</c> or <c>system</c>). The new state comes back as a change.</summary>
    public void SetTheme(string theme) => _scripts?.Call("theme", "setTheme", new BzArgs().String(theme));

    private void Set(string? theme, string? resolved)
    {
        Scheduler.Batch(() =>
        {
            Theme.Value = theme;
            Resolved.Value = resolved;
        });
    }
}
