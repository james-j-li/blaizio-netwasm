using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class LabelSection
{
    public const string Title = "Label";

    public static Node Build() =>
        Div(Class("row"),
            Input(Type("checkbox"), Id("terms")),
            new BzLabel { For = "terms", Attributes = [Id("terms-label")], ChildContent = new Slot(() => "Accept terms and conditions") });
}
