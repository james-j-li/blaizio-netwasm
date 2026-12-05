using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TreeSection
{
    public const string Title = "Tree";

    private sealed class TreeItem
    {
        public required string Id { get; init; }

        public required string Name { get; set; }

        public List<TreeItem>? Children { get; set; }
    }

    private static TreeItem File(string id, string name) => new() { Id = id, Name = name };

    private static TreeItem Folder(string id, string name, params TreeItem[] children) =>
        new() { Id = id, Name = name, Children = [.. children] };

    private static List<TreeItem> Explorer(string p = "") =>
    [
        Folder(p + "src", "src",
            Folder(p + "components", "components", File(p + "button", "Button.razor"), File(p + "tree", "Tree.razor")),
            File(p + "app", "App.razor"),
            File(p + "program", "Program.cs")),
        Folder(p + "docs", "docs", File(p + "readme", "README.md"), File(p + "changelog", "CHANGELOG.md")),
        File(p + "license", "LICENSE"),
    ];

    public static Node Build()
    {
        var selected = new Signal<string?>(null);
        var drag = Explorer("d-");
        BzTree<TreeItem>? dragTree = null;
        dragTree = new BzTree<TreeItem>
        {
            Items = new Prop<IReadOnlyList<TreeItem>>(drag),
            ValueSelector = n => n.Id,
            TextSelector = n => n.Name,
            ChildrenSelector = n => n.Children,
            DefaultExpandedValues = ["d-src"],
            Draggable = true,
            Renamable = true,
            OnRename = r => r.Item.Name = r.Text,
            OnMove = c => c.Apply(drag, n => n.Children, n => n.Id),
            AriaLabel = "Draggable files",
            Attributes = [Id("tree-drag")],
        };

        var big = Enumerable.Range(0, 200).Select(i => Folder("v" + i, "Folder " + i, File("v" + i + "-a", "File " + i + ".a"), File("v" + i + "-b", "File " + i + ".b"))).ToList();

        return Div(Style("display:grid;grid-template-columns:repeat(auto-fit,minmax(18rem,1fr));gap:1.5rem;align-items:start"),
            Div(
                new BzTree<TreeItem>
                {
                    Items = new Prop<IReadOnlyList<TreeItem>>(Explorer()),
                    ValueSelector = n => n.Id,
                    TextSelector = n => n.Name,
                    ChildrenSelector = n => n.Children,
                    DefaultExpandedValues = ["src"],
                    SelectedValue = selected,
                    AriaLabel = "Files",
                    Attributes = [Id("tree-default")],
                },
                P(Style("font-size:.875rem;color:var(--muted-foreground)"), Id("tree-selected"), Text(() => "Selected: " + (selected.Value ?? "none")))),
            Div(
                new BzTree<TreeItem>
                {
                    Items = new Prop<IReadOnlyList<TreeItem>>(Explorer("c-")),
                    ValueSelector = n => n.Id,
                    TextSelector = n => n.Name,
                    ChildrenSelector = n => n.Children,
                    DefaultExpandedValues = ["c-src", "c-components"],
                    Checkable = true,
                    Guides = TreeGuides.Connectors,
                    Searchable = true,
                    AriaLabel = "Checkable files",
                    Attributes = [Id("tree-check")],
                }),
            Div( P(Style("font-size:.875rem;color:var(--muted-foreground)"), "Drag rows, Ctrl+Space to grab, F2 to rename"), dragTree),
            Div(
                new BzTree<TreeItem>
                {
                    Items = new Prop<IReadOnlyList<TreeItem>>(big),
                    ValueSelector = n => n.Id,
                    TextSelector = n => n.Name,
                    ChildrenSelector = n => n.Children,
                    Virtualize = true,
                    SelectionMode = SelectionMode.Multiple,
                    AriaLabel = "Virtualized folders",
                    Attributes = [Id("tree-virtual"), Style("height:18rem;overflow:auto;border:1px solid var(--border);border-radius:var(--radius);padding:.25rem")],
                }));
    }
}
