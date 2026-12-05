using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SortableSection
{
    public const string Title = "Sortable";

    public static Node Build()
    {
        var tasks = new Signal<IReadOnlyList<string>>(new[] { "Write the spec", "Port the component", "Add tests", "Check the screenshots", "Commit" });
        var tiles = new Signal<IReadOnlyList<string>>(new[] { "1", "2", "3", "4", "5", "6" });
        var todo = new Signal<IReadOnlyList<string>>(new[] { "Design", "Build", "Review" });
        var done = new Signal<IReadOnlyList<string>>(new[] { "Plan" });

        // The two lists live here, so the hand-off between them is applied here.
        void Transfer(SortableChange change)
        {
            if (!change.IsCrossList)
            {
                return;
            }

            var from = change.FromId == "sortable-todo" ? todo : done;
            var to = from == todo ? done : todo;
            var source = new List<string>(from.Peek());
            var destination = new List<string>(to.Peek());
            change.Apply(source, destination);
            from.Value = source;
            to.Value = destination;
        }

        Node Column(string id, Signal<IReadOnlyList<string>> items) =>
            new BzSortableList<string>
            {
                Id = id,
                Group = "kanban",
                Items = items,
                ShowPlaceholder = true,
                OnReorder = Transfer,
                ItemContent = new Slot<string>(s => s),
                Attributes = [Style("min-height:10rem;padding:.5rem;border:1px dashed var(--border);border-radius:.75rem")],
            }.Render();

        return Div(Style("display:flex;flex-wrap:wrap;gap:2.5rem;align-items:flex-start"),
            Div(Style("width:18rem"),
                new BzSortableList<string>
                {
                    Id = "sortable-list",
                    Items = tasks,
                    Handle = true,
                    ItemContent = new Slot<string>(s => Span(s)),
                },
                P(Id("sortable-order"), Style("margin-top:.75rem;font-size:.75rem;color:var(--muted-foreground)"), Text(() => string.Join(", ", tasks.Value)))),
            Div(Style("width:14rem"),
                new BzSortableList<string>
                {
                    Id = "sortable-grid",
                    Orientation = SortableOrientation.Grid,
                    Columns = 3,
                    Strategy = SortableStrategy.Swap,
                    Items = tiles,
                    ItemClass = "justify-center aspect-square text-lg font-semibold",
                    ItemContent = new Slot<string>(s => s),
                }),
            Div(Style("display:grid;grid-template-columns:repeat(2,10rem);gap:1rem"),
                Column("sortable-todo", todo),
                Column("sortable-done", done)));
    }
}
