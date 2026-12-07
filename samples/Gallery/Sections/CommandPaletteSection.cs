using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

/// <summary>
/// The app-wide palette and the shortcuts sheet. In an app leave Hotkey at its default (Ctrl/Cmd+K,
/// and ? for the sheet); here they open from the buttons, as this page already uses Ctrl/Cmd+K.
/// </summary>
internal static class CommandPaletteSection
{
    public const string Title = "Command Palette";

    public static Node Build()
    {
        var open = new Signal<bool>(false);
        var shortcuts = new Signal<bool>(false);
        var last = new Signal<string>("nothing yet");

        PaletteCommand Cmd(string label, string group, string? shortcut = null) =>
            new(label, group) { Run = () => last.Value = label, Shortcut = shortcut };

        return Div(Class("flex flex-col gap-3"),
            Div(Class("flex flex-wrap items-center gap-2"),
                new BzSearchTrigger { Open = open, Placeholder = "Search or jump to...", Attributes = [Id("palette-trigger")] },
                new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Sm, OnClick = () => shortcuts.Value = true, Attributes = [Id("shortcuts-trigger")], ChildContent = new Slot(() => "Keyboard shortcuts") }),
            P(Class("m-0 text-sm text-muted-foreground"), "Last command: ", Span(Id("palette-last"), Text(() => last.Value))),
            new BzCommandPalette
            {
                Open = open,
                Hotkey = null,
                Commands =
                [
                    Cmd("Dashboard", "Go to", "g+d"),
                    Cmd("Issues", "Go to", "g+i"),
                    Cmd("Settings", "Go to"),
                    Cmd("Create issue", "Actions", "c"),
                    Cmd("Invite teammate", "Actions"),
                    Cmd("Toggle theme", "Preferences") with { Hint = "Light / dark" },
                ],
            },
            new BzShortcutsDialog
            {
                Open = shortcuts,
                Hotkey = null,
                Groups =
                [
                    new("General", [new("mod+k", "Open the command palette"), new("mod+b", "Toggle the sidebar"), new("shift+?", "Show shortcuts")]),
                    new("Issues", [new("c", "Create issue"), new("e", "Edit"), new("mod+enter", "Save")]),
                ],
            });
    }
}
