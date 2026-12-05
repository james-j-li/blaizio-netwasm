using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class KbdSection
{
    public const string Title = "Kbd";

    public static Node Build()
    {
        var fired = new Signal<int>(0);
        return Div(Class("row"),
            new BzKbd { Key = "mod+k", OnTrigger = () => fired.Value++, Attributes = [Id("kbd-hotkey")] },
            new BzKbdGroup
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzKbd { ChildContent = new Slot(() => "Shift") },
                    new BzKbd { Key = "enter" },
                }),
            },
            new BzKbd { Key = "shift+alt+arrowup" },
            Span("Pressed Ctrl+K: ", Span(Id("kbd-fired"), Text(() => fired.Value))));
    }
}
