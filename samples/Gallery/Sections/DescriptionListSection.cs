using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class DescriptionListSection
{
    public const string Title = "Description List";

    public static Node Build() => new BzDescriptionList
    {
        Columns = 2,
        Attributes = [Id("description-list")],
        ChildContent = new Slot(() => new Content[]
        {
            new BzDescriptionItem { Term = "Status", ChildContent = new Slot(() => new BzStatus { Tone = StatusTone.Success, Label = "Ready" }) },
            new BzDescriptionItem { Term = "Environment", ChildContent = new Slot(() => "Production") },
            new BzDescriptionItem { Term = "Branch", ChildContent = new Slot(() => Code(Class("font-mono text-xs"), "main")) },
            new BzDescriptionItem { Term = "Commit", ChildContent = new Slot(() => Code(Class("font-mono text-xs"), "4f2a9c1")) },
            new BzDescriptionItem { Term = "Region", ChildContent = new Slot(() => "Stockholm (eu-north-1)") },
            new BzDescriptionItem { Term = "Duration", ChildContent = new Slot(() => "48s") },
        }),
    }.Render();
}
