// Port of Blaizio.Ui's BzThemeSwitcher and BzThemeToggle over ThemeService. Left out: BzThemeMenu
// (a DropdownMenu, owned by another porting group), ThemeSwitcherBase's per-component JS watch
// (ThemeService watches once for the page) and Blazor's prerender handling.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Segmented theme switcher: a button group of system / light / dark that reflects the persisted
/// preference (so "system" stays active while it resolves to dark). Radiogroup semantics; the
/// active option carries <c>aria-checked</c> and <c>data-state="on"</c>. Until the preference is
/// known no option is active.
/// </summary>
public sealed class BzThemeSwitcher : Component
{
    /// <summary>Show the follow-the-OS option. Defaults to <see langword="true"/>.</summary>
    public bool ShowSystem { get; set; } = true;

    public string Label { get; set; } = "Theme";

    public string LightLabel { get; set; } = "Light theme";

    public string DarkLabel { get; set; } = "Dark theme";

    public string SystemLabel { get; set; } = "System theme";

    internal const string GroupClasses =
        "bz-button-group flex w-fit items-stretch has-[>[data-slot=button-group]]:gap-2 " +
        "[&>*]:focus-visible:relative [&>*]:focus-visible:z-10 [&>input]:flex-1 " +
        "[&>*:not(:first-child)]:rounded-s-none [&>*:not(:first-child)]:-ms-px [&>*:not(:last-child)]:rounded-e-none";

    internal const string ItemClasses =
        "bz-theme-switcher-item text-muted-foreground hover:text-foreground " +
        "aria-checked:bg-accent aria-checked:text-accent-foreground";

    protected override Node Build()
    {
        var theme = ThemeService.Current;
        theme.Follow();

        Node Option(string value, Icon icon, string label) => new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.IconSm,
            Attributes =
            [
                Attr("role", "radio"),
                Attr("aria-label", label),
                Attr("aria-checked", () => theme.Theme.Value == value ? "true" : "false"),
                Attr("data-state", () => theme.Theme.Value == value ? "on" : "off"),
                Class(ItemClasses),
            ],
            OnClick = () => theme.SetTheme(value),
            ChildContent = new Slot(() => new BzIcon { Icon = icon }),
        }.Render();

        return Div(
            Attr("role", "radiogroup"),
            Attr("aria-label", Label),
            Attr("data-slot", "theme-switcher"),
            Attr("data-orientation", "horizontal"),
            Primitive.Splat(Attributes, GroupClasses + " bz-theme-switcher"),
            ShowSystem ? Option("system", BzGlyphs.DeviceDesktop, SystemLabel) : Spread(),
            Option("light", BzGlyphs.Sun, LightLabel),
            Option("dark", BzGlyphs.Moon, DarkLabel));
    }
}

/// <summary>
/// One-button theme toggle. By default it flips light / dark, showing a sun while light is on
/// screen and a moon while dark is. With <see cref="ShowSystem"/> it cycles light, dark, system
/// and shows the preference's icon. Until the theme is known the flip draws both icons and lets
/// the <c>dark</c> class on <c>&lt;html&gt;</c> pick one.
/// </summary>
public sealed class BzThemeToggle : Component
{
    /// <summary>Screen-reader label. Defaults to "Toggle theme".</summary>
    public string Label { get; set; } = "Toggle theme";

    /// <summary>Include "system" in the cycle. Defaults to <see langword="false"/>.</summary>
    public bool ShowSystem { get; set; }

    protected override Node Build()
    {
        var theme = ThemeService.Current;
        theme.Follow();
        var showSystem = ShowSystem;

        string? Shown() => showSystem
            ? theme.Theme.Value switch { "light" => "light", "dark" => "dark", _ => "system" }
            : theme.Resolved.Value is null ? null : theme.Resolved.Value == "dark" ? "dark" : "light";

        Node Glyph(string key, Icon icon, string? hint) =>
            new BzIcon { Icon = icon, Attributes = [Attr("data-theme-icon", key), Class(() => Shown() switch
            {
                null when !showSystem => hint,
                var s when s == key => null,
                _ => "hidden",
            })] }.Render();

        return new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Icon,
            Attributes = [Class("bz-theme-toggle"), Splat(Attributes)],
            OnClick = () => theme.SetTheme(showSystem
                ? theme.Theme.Value switch { "light" => "dark", "dark" => "system", _ => "light" }
                : (theme.Resolved.Value ?? "light") == "dark" ? "light" : "dark"),
            ChildContent = new Slot(() => new Content[]
            {
                Glyph("light", BzGlyphs.Sun, "dark:hidden"),
                Glyph("dark", BzGlyphs.Moon, "hidden dark:block"),
                showSystem ? Glyph("system", BzGlyphs.DeviceDesktop, null) : Spread(),
                Span(Class("sr-only"), Text(Label)),
            }),
        }.Render();
    }
}
