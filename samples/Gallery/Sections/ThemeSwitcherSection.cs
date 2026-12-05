using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ThemeSwitcherSection
{
    public const string Title = "ThemeSwitcher";

    public static Node Build() =>
        Div(Class("row"), Style("display:flex;gap:1rem;align-items:center;flex-wrap:wrap"),
            new BzThemeSwitcher { Attributes = [Id("theme-switcher")] },
            new BzThemeSwitcher { ShowSystem = false, Attributes = [Id("theme-switcher-nosystem")] },
            new BzThemeToggle { Attributes = [Id("theme-toggle")] },
            new BzThemeToggle { ShowSystem = true, Attributes = [Id("theme-cycle")] });
}
