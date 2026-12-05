using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class TreeTests
{
    private sealed class N(string id, params N[] kids)
    {
        public string Id { get; } = id;

        public string Name { get; set; } = id;

        public List<N>? Kids { get; } = kids.Length == 0 ? null : kids.ToList();
    }

    private static List<N> Data() =>
    [
        new N("docs", new N("a"), new N("b")),
        new N("src", new N("lib", new N("x"), new N("y")), new N("main")),
        new N("readme"),
    ];

    private static TestRenderer Render(BaseTree<N> tree, FakeScripts? scripts = null) =>
        TestRenderer.Render(tree, new Services().Add<IBzScripts>(scripts ?? new FakeScripts()));

    private static BaseTree<N> Tree(List<N> data) => new()
    {
        Items = new Prop<IReadOnlyList<N>>(data),
        ValueSelector = n => n.Id,
        TextSelector = n => n.Name,
        ChildrenSelector = n => n.Kids,
    };

    private static TestElement Item(TestRenderer r, string value) => r.Find($"[role=treeitem][data-value={value}]");

    private static TestElement Row(TestRenderer r, string value) => r.Find($"[data-tree-row][data-value={value}]");

    [Fact]
    public void Roots_render_as_treeitems_with_their_position_and_the_first_is_the_tab_stop()
    {
        using var r = Render(Tree(Data()));

        var tree = r.Find("[role=tree]");
        Assert.Equal("Tree", tree.GetAttribute("aria-label"));
        var items = r.FindAll("[role=treeitem]");
        Assert.Equal(["docs", "src", "readme"], items.Select(i => i.GetAttribute("data-value")));
        Assert.Equal("2", Item(r, "src").GetAttribute("aria-posinset"));
        Assert.Equal("3", Item(r, "src").GetAttribute("aria-setsize"));
        Assert.Equal("1", Item(r, "src").GetAttribute("aria-level"));
        Assert.Equal("false", Item(r, "src").GetAttribute("aria-expanded"));
        Assert.Null(Item(r, "readme").GetAttribute("aria-expanded"));
        Assert.Equal("0", Item(r, "docs").GetAttribute("tabindex"));
        Assert.Equal("-1", Item(r, "src").GetAttribute("tabindex"));
        Assert.Empty(r.FindAll("[role=group]"));
    }

    [Fact]
    public void Clicking_a_branch_selects_and_expands_it()
    {
        var expanded = new List<IReadOnlyList<string>>();
        var selected = new List<string?>();
        var tree = Tree(Data());
        tree.OnExpandedValuesChange = expanded.Add;
        tree.OnSelectedValueChange = selected.Add;
        using var r = Render(tree);

        r.Click(Row(r, "src"));

        Assert.Equal("true", Item(r, "src").GetAttribute("aria-expanded"));
        Assert.Equal("open", Item(r, "src").GetAttribute("data-state"));
        Assert.Equal("true", Item(r, "src").GetAttribute("aria-selected"));
        Assert.Equal("false", Item(r, "docs").GetAttribute("aria-selected"));
        var group = r.Find("[role=group]");
        Assert.Equal(["lib", "main"], group.Children.Select(c => c.GetAttribute("data-value")));
        Assert.Equal("2", Item(r, "lib").GetAttribute("aria-level"));
        Assert.Equal(["src"], expanded.Single());
        Assert.Equal(["src"], selected);
    }

    [Fact]
    public void The_arrow_keys_walk_the_visible_nodes_and_open_and_close_branches()
    {
        using var r = Render(Tree(Data()));

        r.KeyDown(Item(r, "docs"), "ArrowDown");
        Assert.Equal("0", Item(r, "src").GetAttribute("tabindex"));
        Assert.Equal("-1", Item(r, "docs").GetAttribute("tabindex"));
        Assert.True(Item(r, "src").HasAttribute("data-focus"));

        r.KeyDown(Item(r, "src"), "ArrowRight");
        Assert.Equal("true", Item(r, "src").GetAttribute("aria-expanded"));

        r.KeyDown(Item(r, "src"), "ArrowRight");
        Assert.Equal("0", Item(r, "lib").GetAttribute("tabindex"));

        r.KeyDown(Item(r, "lib"), "ArrowLeft");
        Assert.Equal("0", Item(r, "src").GetAttribute("tabindex"));

        r.KeyDown(Item(r, "src"), "ArrowLeft");
        Assert.Equal("false", Item(r, "src").GetAttribute("aria-expanded"));

        r.KeyDown(Item(r, "src"), "End");
        Assert.Equal("0", Item(r, "readme").GetAttribute("tabindex"));

        r.KeyDown(Item(r, "readme"), "d");
        Assert.Equal("0", Item(r, "docs").GetAttribute("tabindex"));
    }

    [Fact]
    public void A_controlled_expansion_follows_its_signal()
    {
        var expanded = new Signal<IReadOnlyList<string>>(["src"]);
        var tree = Tree(Data());
        tree.ExpandedValues = expanded;
        using var r = Render(tree);

        Assert.NotNull(Item(r, "lib"));
        expanded.Value = ["src", "lib"];
        Assert.Equal("3", Item(r, "x").GetAttribute("aria-level"));
        expanded.Value = [];
        Assert.Empty(r.FindAll("[data-value=lib]"));
    }

    [Fact]
    public void Checking_a_leaf_makes_its_branch_mixed_and_checking_the_branch_checks_every_leaf()
    {
        var tree = Tree(Data());
        tree.Checkable = true;
        tree.DefaultExpandedValues = ["docs"];
        var changes = new List<IReadOnlyList<string>>();
        tree.OnCheckedValuesChange = changes.Add;
        using var r = Render(tree);

        r.Click(Item(r, "a").Find("[role=checkbox]"));
        Assert.Equal("mixed", Item(r, "docs").GetAttribute("aria-checked"));
        Assert.Equal("indeterminate", Row(r, "docs").Find("[role=checkbox]").GetAttribute("data-state"));

        r.Click(Row(r, "docs").Find("[role=checkbox]"));
        Assert.Equal("true", Item(r, "docs").GetAttribute("aria-checked"));
        Assert.Equal("true", Item(r, "b").GetAttribute("aria-checked"));
        Assert.Equal(["a", "b"], changes.Last().OrderBy(v => v));

        // Space on a node toggles its check.
        r.KeyDown(Item(r, "docs"), " ");
        Assert.Equal("false", Item(r, "docs").GetAttribute("aria-checked"));
        Assert.Empty(changes.Last());
    }

    [Fact]
    public void Multiple_selection_takes_ctrl_and_shift_clicks()
    {
        var tree = Tree(Data());
        tree.SelectionMode = SelectionMode.Multiple;
        using var r = Render(tree);

        Assert.Equal("true", r.Find("[role=tree]").GetAttribute("aria-multiselectable"));
        r.Click(Row(r, "docs"));
        r.Dispatch(Row(r, "readme"), new DomEvent("click", modifiers: EventModifiers.Shift));

        Assert.Equal("true", Item(r, "readme").GetAttribute("aria-selected"));
        Assert.Equal("true", Item(r, "src").GetAttribute("aria-selected"));

        r.Dispatch(Row(r, "src"), new DomEvent("click", modifiers: EventModifiers.Ctrl));
        Assert.Equal("false", Item(r, "src").GetAttribute("aria-selected"));
        Assert.Equal("true", Item(r, "docs").GetAttribute("aria-selected"));
    }

    [Fact]
    public void A_search_keeps_the_matches_and_their_ancestors_open_and_marks_the_term()
    {
        var search = new Signal<string?>(null);
        var tree = Tree(Data());
        tree.Search = new Prop<string?>(() => search.Value);
        using var r = Render(tree);

        search.Value = "ma";

        Assert.Equal(["src", "main"], r.FindAll("[role=treeitem]").Select(i => i.GetAttribute("data-value")));
        Assert.Equal("true", Item(r, "src").GetAttribute("aria-expanded"));
        Assert.Equal("ma", Row(r, "main").Find("mark[data-part=tree-match]").Text);
        Assert.Equal("main", Row(r, "main").Find("[data-part=text]").Text);

        search.Value = "";
        Assert.Equal(["docs", "src", "readme"], r.FindAll("[role=treeitem]").Select(i => i.GetAttribute("data-value")));
    }

    [Fact]
    public void A_keyboard_grab_moves_the_node_through_OnMove_and_the_tree_shows_the_result()
    {
        var data = Data();
        var tree = Tree(data);
        tree.Draggable = true;
        var moves = new List<TreeChange>();
        tree.OnMove = c =>
        {
            moves.Add(c);
            c.Apply(data, n => n.Kids, n => n.Id);
        };
        using var r = Render(tree);

        r.KeyDown(Item(r, "readme"), " ", EventModifiers.Ctrl);
        Assert.True(Item(r, "readme").HasAttribute("data-grabbed"));
        Assert.StartsWith("Grabbed readme.", r.Find("[role=status]").Text);

        r.KeyDown(Item(r, "readme"), "ArrowUp");

        var move = Assert.Single(moves);
        Assert.Equal("readme", move.SourceValue);
        Assert.Equal("src", move.TargetValue);
        Assert.Equal(TreeDropPosition.Before, move.Position);
        Assert.Equal(["docs", "readme", "src"], r.FindAll("[role=treeitem]").Select(i => i.GetAttribute("data-value")));

        r.KeyDown(Item(r, "readme"), "Enter");
        Assert.False(Item(r, "readme").HasAttribute("data-grabbed"));
        Assert.Equal("Dropped.", r.Find("[role=status]").Text);
    }

    [Fact]
    public void F2_renames_a_node_and_Enter_commits_it()
    {
        var data = Data();
        var tree = Tree(data);
        tree.Renamable = true;
        TreeRename<N>? renamed = null;
        tree.OnRename = e =>
        {
            renamed = e;
            e.Item.Name = e.Text;
        };
        using var r = Render(tree);

        r.KeyDown(Item(r, "readme"), "F2");
        var input = Item(r, "readme").Find("input[data-part=rename-input]");
        Assert.Equal("readme", input.Value);
        r.Input(input, "README.md");
        r.KeyDown(input, "Enter");

        Assert.Equal("README.md", renamed!.Text);
        Assert.Empty(r.FindAll("input"));
        Assert.Equal("README.md", Item(r, "readme").Find("[data-part=text]").Text);
    }

    [Fact]
    public async Task A_lazy_branch_loads_its_children_on_first_expansion()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<N>>();
        var tree = Tree([new N("lazy")]);
        tree.HasChildrenSelector = n => n.Id == "lazy";
        tree.LoadChildren = _ => gate.Task;
        using var r = Render(tree);

        r.Click(Row(r, "lazy"));
        Assert.Equal("true", Item(r, "lazy").GetAttribute("aria-busy"));
        Assert.Equal("false", Item(r, "lazy").GetAttribute("aria-expanded"));

        gate.SetResult([new N("child")]);
        await Task.Yield();
        Scheduler.Flush();

        Assert.Null(Item(r, "lazy").GetAttribute("aria-busy"));
        Assert.Equal("true", Item(r, "lazy").GetAttribute("aria-expanded"));
        Assert.Equal("2", Item(r, "child").GetAttribute("aria-level"));
    }

    [Fact]
    public void TreeChange_Apply_refuses_a_drop_into_the_nodes_own_subtree()
    {
        var data = Data();
        var change = new TreeChange { SourceValue = "src", TargetValue = "lib", Position = TreeDropPosition.Inside, FromId = "t", ToId = "t" };
        Assert.False(change.Apply(data, n => n.Kids, n => n.Id));
        Assert.Equal(["docs", "src", "readme"], data.Select(n => n.Id));
    }
}
