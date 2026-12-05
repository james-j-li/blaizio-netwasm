using BlaizioNw;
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
            new BzThemeToggle { ShowSystem = true, Attributes = [Id("theme-cycle")] },
            // The whole theme picker is one component: drop it into any menu.
            new BzDropdownMenu
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuTrigger
                    {
                        RenderAs = new Slot<BzRenderProps>(p => new BzButton { Variant = ButtonVariant.Outline, Attributes = [Attr("data-test", "theme-menu-trigger"), Splat(p.Attributes)], ChildContent = new Slot(() => "Account") }),
                    },
                    new BzDropdownMenuContent
                    {
                        Attributes = [Class("w-48"), Id("theme-menu-content")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDropdownMenuItem { ChildContent = new Slot(() => "Settings") },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuLabel { ChildContent = new Slot(() => "Appearance") },
                            new BzThemeMenu { Attributes = [Id("theme-menu")] },
                            new BzDropdownMenuSeparator(),
                            new BzDropdownMenuItem { ChildContent = new Slot(() => "Sign out") },
                        }),
                    },
                }),
            });
}
