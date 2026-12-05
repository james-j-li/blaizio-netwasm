using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SpinnerSection
{
    public const string Title = "Spinner";

    public static Node Build() => Div(Class("row"),
        new BzSpinner { Attributes = [Id("spinner-default")] },
        new BzSpinner { Label = "Saving", Attributes = [Class("size-6")] },
        new BzSpinner { Attributes = [Class("size-8 text-primary")] },
        new BzButton { Disabled = true, ChildContent = new Slot(() => new Content[] { new BzSpinner(), "Please wait" }) });
}
