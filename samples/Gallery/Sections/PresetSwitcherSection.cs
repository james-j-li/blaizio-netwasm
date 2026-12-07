using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

/// <summary>
/// The two colour presets: Nova (default) and the opt-in Nova Calm. Switching applies to the whole
/// page and is remembered; or set class="preset-calm" on &lt;html&gt; yourself.
/// </summary>
internal static class PresetSwitcherSection
{
    public const string Title = "Theme Presets";

    public static Node Build() => Div(Class("flex flex-col gap-4"),
        Div(Class("flex flex-wrap items-center gap-3"),
            new BzPresetSwitcher { Attributes = [Id("preset-switcher")] },
            new BzThemeToggle()),
        Div(Class("grid gap-3 sm:grid-cols-3"),
            Swatch("Primary", "bg-primary"),
            Swatch("Sidebar", "bg-sidebar border border-sidebar-border"),
            Swatch("Muted", "bg-muted")),
        Div(Class("flex flex-wrap items-center gap-2"),
            new BzButton { ChildContent = new Slot(() => "Primary") },
            new BzButton { Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "Outline") },
            new BzButton { Variant = ButtonVariant.Ghost, ChildContent = new Slot(() => "Ghost") },
            new BzBadge { ChildContent = new Slot(() => "Badge") },
            new BzStatus { Soft = true, Tone = StatusTone.Success, Label = "Operational" }));

    private static Node Swatch(string label, string classes) => Div(Class("flex items-center gap-2 text-sm"),
        Span(Class("size-8 rounded-md " + classes)),
        Span(Class("text-muted-foreground"), label));
}
