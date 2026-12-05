using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class SortableTests
{
    private static (TestRenderer r, FakeScripts scripts, Signal<IReadOnlyList<string>> items, List<SortableChange> changes) Render(
        Func<string, bool>? disabled = null)
    {
        var scripts = new FakeScripts();
        var items = new Signal<IReadOnlyList<string>>(new[] { "a", "b", "c", "d" });
        var changes = new List<SortableChange>();
        var app = new BzSortableList<string>
        {
            Id = "list",
            Items = items,
            DisabledSelector = disabled,
            OnReorder = changes.Add,
            ItemContent = new Slot<string>(s => s),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, items, changes);
    }

    private static string Order(TestRenderer r) => string.Concat(r.FindAll("[data-slot=sortable-item]").Select(e => e.Text));

    private static string Key(TestRenderer r, FakeScripts scripts, string text, string key)
    {
        var item = r.FindAll("[data-slot=sortable-item]").Single(e => e.Text == text);
        scripts.Find("sortable.createSortable").Callback("NotifyItemKeyDown", $"[\"{item.GetAttribute("data-sortable-item-id")}\",\"{key}\"]");
        Scheduler.Flush();
        return r.Find("[role=status]").Text;
    }

    [Fact]
    public void Renders_the_list_with_one_tab_stop_and_a_live_region()
    {
        var (r, _, _, _) = Render();
        using (r)
        {
            var root = r.Find("[data-slot=sortable]");
            Assert.Equal("list", root.GetAttribute("id"));
            Assert.Equal("vertical", root.GetAttribute("data-orientation"));
            Assert.Equal("sort", root.GetAttribute("data-strategy"));
            var items = r.FindAll("[data-slot=sortable-item]");
            Assert.Equal("abcd", Order(r));
            Assert.Equal(["0", "-1", "-1", "-1"], items.Select(i => i.GetAttribute("tabindex")));
            Assert.All(items, i => Assert.Equal("sortable item", i.GetAttribute("aria-roledescription")));
            Assert.Equal("assertive", r.Find("[role=status]").GetAttribute("aria-live"));
        }
    }

    [Fact]
    public void Space_grabs_arrows_move_and_space_drops()
    {
        var (r, scripts, items, changes) = Render();
        using (r)
        {
            Assert.StartsWith("Grabbed item 2 of 4", Key(r, scripts, "b", " "));
            var b = r.FindAll("[data-slot=sortable-item]").Single(e => e.Text == "b");
            Assert.Equal("true", b.GetAttribute("aria-grabbed"));
            Assert.Equal("true", b.GetAttribute("data-grabbed"));

            Assert.Equal("Moved to position 3 of 4.", Key(r, scripts, "b", "ArrowDown"));
            Assert.Equal("acbd", Order(r));
            Assert.Equal(["a", "c", "b", "d"], items.Value);
            Assert.Equal(new SortableChange { From = 1, To = 2, FromId = "list", ToId = "list", Strategy = SortableStrategy.Sort }, changes.Single());
            // The tab stop followed the moved item.
            Assert.Equal("0", b.GetAttribute("tabindex"));

            Assert.Equal("Moved to position 1 of 4.", Key(r, scripts, "b", "Home"));
            Assert.Equal("bacd", Order(r));
            Assert.Equal("Dropped at position 1 of 4.", Key(r, scripts, "b", "Enter"));
            Assert.Null(b.GetAttribute("data-grabbed"));
        }
    }

    [Fact]
    public void Escape_puts_the_item_back()
    {
        var (r, scripts, _, _) = Render();
        using (r)
        {
            Key(r, scripts, "a", " ");
            Key(r, scripts, "a", "End");
            Assert.Equal("bcda", Order(r));
            Assert.Equal("Move cancelled.", Key(r, scripts, "a", "Escape"));
            Assert.Equal("abcd", Order(r));
        }
    }

    [Fact]
    public void Arrows_without_a_grab_move_the_tab_stop_over_disabled_items()
    {
        var (r, scripts, _, changes) = Render(s => s == "b");
        using (r)
        {
            var items = r.FindAll("[data-slot=sortable-item]");
            Assert.Equal("true", items[1].GetAttribute("data-disabled"));
            Key(r, scripts, "a", "ArrowDown");
            Assert.Equal(["-1", "-1", "0", "-1"], items.Select(i => i.GetAttribute("tabindex")));
            // A disabled item ignores keys; nothing was reordered.
            Key(r, scripts, "b", " ");
            Assert.Null(items[1].GetAttribute("data-grabbed"));
            Assert.Empty(changes);
        }
    }

    [Fact]
    public void A_pointer_drop_is_reported_applied_and_settled()
    {
        var (r, scripts, items, changes) = Render();
        using (r)
        {
            var script = scripts.Find("sortable.createSortable");
            script.Callback("NotifyReorder", "[3,0,\"list\",\"list\",false]");
            Scheduler.Flush();
            Assert.Equal("dabc", Order(r));
            Assert.Equal(["d", "a", "b", "c"], items.Value);
            Assert.Contains("settle", script.Invoked);

            script.Callback("NotifyReorder", "[0,3,\"list\",\"list\",true]");
            Scheduler.Flush();
            Assert.Equal("cabd", Order(r));
            Assert.Equal(SortableStrategy.Swap, changes[1].Strategy);
        }
    }

    [Fact]
    public void Apply_handles_sort_swap_and_cross_list()
    {
        var list = new List<int> { 1, 2, 3 };
        new SortableChange { From = 0, To = 2 }.Apply(list);
        Assert.Equal([2, 3, 1], list);
        new SortableChange { From = 0, To = 2, Strategy = SortableStrategy.Swap }.Apply(list);
        Assert.Equal([1, 3, 2], list);
        new SortableChange { From = 9, To = 0 }.Apply(list);
        Assert.Equal([1, 3, 2], list);

        var cross = new SortableChange { From = 0, To = 1, FromId = "x", ToId = "y" };
        cross.Apply(list);
        Assert.Equal([1, 3, 2], list);
        var other = new List<int> { 7, 8 };
        cross.Apply(list, other);
        Assert.Equal([3, 2], list);
        Assert.Equal([7, 1, 8], other);
    }
}
