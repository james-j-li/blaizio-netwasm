using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class InputTagsTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Component c)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(c, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    private static (TestRenderer r, FakeScripts scripts, Signal<IReadOnlyList<string>> values) Tags(int? max = null, bool duplicates = false)
    {
        var values = new Signal<IReadOnlyList<string>>(["one"]);
        var (r, scripts) = Render(new BzInputTags
        {
            Values = values,
            MaxTags = max,
            AllowDuplicates = duplicates,
            Name = "tags",
            InputAttributes = [Id("tags")],
        });
        return (r, scripts, values);
    }

    private static string[] Chips(TestRenderer r) =>
        r.FindAll("[data-slot=input-tags-chip]").Select(c => c.GetAttribute("data-value")!).ToArray();

    [Fact]
    public void Enter_or_a_delimiter_commits_and_a_duplicate_is_dropped()
    {
        var (r, scripts, values) = Tags();
        using (r)
        {
            var input = r.Find("#tags");
            Assert.Contains(scripts.Live, c => c.Name == "inputTags.createInputTags");

            r.Input(input, " two ");
            r.KeyDown(input, "Enter");
            Assert.Equal(["one", "two"], values.Value);
            Assert.Equal("", input.Value);

            r.Input(input, "one");
            r.KeyDown(input, ",");
            Assert.Equal(["one", "two"], values.Value);
            Assert.Equal("", input.Value);
            Assert.Equal(["one", "two"], Chips(r));
            Assert.Equal(["one", "two"], r.FindAll("input[type=hidden]").Select(h => h.GetAttribute("value")));
        }
    }

    [Fact]
    public void Pasted_text_splits_on_the_delimiters_and_keeps_the_tail()
    {
        var (r, scripts, values) = Tags();
        using (r)
        {
            r.Input(r.Find("#tags"), "a, b,c");
            Assert.Equal(["one", "a", "b"], values.Value);
            Assert.Equal("c", r.Find("#tags").Value);
            Assert.Contains("inputTags.setInputText", scripts.Calls);
        }
    }

    [Fact]
    public void Backspace_in_an_empty_input_and_the_remove_button_take_tags_away()
    {
        var (r, _, values) = Tags();
        using (r)
        {
            var input = r.Find("#tags");
            r.Input(input, "two");
            r.KeyDown(input, "Enter");

            r.Click(r.FindAll("[data-slot=input-tags-chip-remove]")[0]);
            Assert.Equal(["two"], values.Value);
            Assert.Equal(input, r.Focused);

            r.Input(input, "x");
            r.KeyDown(input, "Backspace");   // text in the box: Backspace is the browser's
            Assert.Equal(["two"], values.Value);
            r.Input(input, "");
            r.KeyDown(input, "Backspace");
            Assert.Empty(values.Value);
            Assert.Empty(Chips(r));
        }
    }

    [Fact]
    public void At_max_tags_a_commit_is_refused_and_the_text_stays()
    {
        var (r, _, values) = Tags(max: 1);
        using (r)
        {
            var input = r.Find("#tags");
            r.Input(input, "two");
            r.KeyDown(input, "Enter");
            Assert.Equal(["one"], values.Value);
            Assert.Equal("two", input.Value);
        }
    }

    [Fact]
    public void A_press_in_the_box_focuses_the_input()
    {
        var (r, _, _) = Tags();
        using (r)
        {
            r.Click(r.Find("[data-slot=input-tags]"));
            Assert.Equal(r.Find("#tags"), r.Focused);
        }
    }

}
