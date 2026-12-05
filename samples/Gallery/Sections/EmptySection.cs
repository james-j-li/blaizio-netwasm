using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class EmptySection
{
    public const string Title = "Empty";

    public static Node Build() =>
        new BzEmpty
        {
            Attributes = [Style("border:1px dashed var(--border);border-radius:var(--radius)")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzEmptyHeader
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzEmptyMedia { Variant = EmptyMediaVariant.Icon, ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }) },
                        new BzEmptyTitle { ChildContent = new Slot(() => "No projects yet") },
                        new BzEmptyDescription { ChildContent = new Slot(() => "You have not created any projects. Get started by creating your first one.") },
                    }),
                },
                new BzEmptyContent { ChildContent = new Slot(() => new BzButton { ChildContent = new Slot(() => "Create project") }) },
            }),
        }.Render();
}
