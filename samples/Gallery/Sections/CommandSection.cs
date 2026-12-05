using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CommandSection
{
    public const string Title = "Command";

    public static Node Build()
    {
        var last = new Signal<string>("none");
        var dialogOpen = new Signal<bool>(false);
        Slot T(string s) => new(() => s);
        return Div(Class("row"),
            new BzCommand
            {
                Label = "Commands",
                Attributes = [Attr("data-test", "cmd"), Style("width:20rem;border:1px solid var(--border);border-radius:var(--radius)")],
                ChildContent = new Slot(() => Parts(last)),
            },
            new BzButton { Variant = ButtonVariant.Outline, Attributes = [Attr("data-test", "cmd-dialog-open")], OnClick = () => dialogOpen.Value = true, ChildContent = T("Open palette") },
            new BzCommandDialog
            {
                Open = dialogOpen,
                Description = "Search for a command to run.",
                ChildContent = new Slot(() => Parts(last, "cmd-dialog")),
            },
            P(Id("cmd-state"), Text(() => "selected: " + last.Value)));
    }

    private static Content[] Parts(Signal<string> last, string prefix = "cmd")
    {
        Slot T(string s) => new(() => s);
        return new Content[]
        {
            new BzCommandInput { Placeholder = "Type a command or search...", Attributes = [Attr("data-test", prefix + "-input")] },
            new BzCommandList
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCommandEmpty { Attributes = [Attr("data-test", prefix + "-empty")], ChildContent = T("No results found.") },
                    new BzCommandGroup
                    {
                        Heading = "Suggestions",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCommandItem { Value = "Calendar", OnSelect = v => last.Value = v, ChildContent = T("Calendar") },
                            new BzCommandItem { Value = "Search Emoji", Keywords = ["smiley"], OnSelect = v => last.Value = v, ChildContent = T("Search Emoji") },
                            new BzCommandItem { Value = "Calculator", Disabled = true, ChildContent = T("Calculator") },
                        }),
                    },
                    new BzCommandSeparator(),
                    new BzCommandGroup
                    {
                        Heading = "Settings",
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCommandItem { Value = "Profile", OnSelect = v => last.Value = v, ChildContent = new Slot(() => new Content[] { "Profile", new BzCommandShortcut { ChildContent = T("⌘P") } }) },
                            new BzCommandItem { Value = "Settings", OnSelect = v => last.Value = v, ChildContent = new Slot(() => new Content[] { "Settings", new BzCommandShortcut { ChildContent = T("⌘S") } }) },
                        }),
                    },
                }),
            },
        };
    }
}
