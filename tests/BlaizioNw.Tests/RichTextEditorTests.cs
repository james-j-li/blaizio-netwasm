using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class RichTextEditorTests
{
    private const string Script = "richText.createRichText";

    // The first string argument of an Invoke, unquoted.
    private static string Arg(string json) => BzJsonValue.Parse(json)[0].AsString() ?? "";

    [Fact]
    public void Mounting_creates_the_editor_and_sends_the_document()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzRichTextEditor { DefaultMarkdown = "# Hi\n\nSome **bold**." }, scripts);

        var created = scripts.Find(Script);
        Assert.Equal(2, created.Args.Elements.Count);
        var setDoc = Assert.Single(created.InvokedWith, i => i.Method == "setDoc");
        var doc = MdJson.Read(Arg(setDoc.Args));
        Assert.Equal("# Hi\n\nSome **bold**.\n", Markdown.Write(doc));

        var content = r.Find("[data-slot=rich-text-content]");
        Assert.Equal("textbox", content.GetAttribute("role"));
        Assert.Equal("true", content.GetAttribute("aria-multiline"));
        Assert.Equal("sentences", content.GetAttribute("autocapitalize"));
    }

    [Fact]
    public void An_edit_comes_back_as_Markdown_and_is_not_sent_again()
    {
        var scripts = new FakeScripts();
        var markdown = new Signal<string>("Hello");
        var changes = new List<string>();
        using var r = TestHost.Render(new BzRichTextEditor { Markdown = markdown, OnChange = changes.Add }, scripts);
        var created = scripts.Find(Script);
        var before = created.InvokedWith.Count(i => i.Method == "setDoc");

        var json = MdJson.Write(Markdown.Parse("Hello *world*\n\n- one\n- two"));
        created.Callback("OnChange", new BzArgs().String(json).ToJson());

        Assert.Equal("Hello *world*\n\n- one\n- two\n", markdown.Value);
        Assert.Equal(["Hello *world*\n\n- one\n- two\n"], changes);
        // The editor already shows it: no echo back.
        Assert.Equal(before, created.InvokedWith.Count(i => i.Method == "setDoc"));
    }

    [Fact]
    public void A_change_from_outside_is_sent_to_the_surface()
    {
        var scripts = new FakeScripts();
        var markdown = new Signal<string>("One");
        using var r = TestHost.Render(new BzRichTextEditor { Markdown = markdown }, scripts);
        var created = scripts.Find(Script);

        markdown.Value = "## Two";

        var last = created.InvokedWith.Last(i => i.Method == "setDoc");
        Assert.Equal("## Two\n", Markdown.Write(MdJson.Read(Arg(last.Args))));
    }

    [Fact]
    public void A_toolbar_button_runs_its_command()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzRichTextEditor(), scripts);
        var created = scripts.Find(Script);

        r.Click(r.Find("[data-command=bold]"));
        r.Click(r.Find("[data-command=ul]"));

        var execs = created.InvokedWith.Where(i => i.Method == "exec").Select(i => Arg(i.Args)).ToList();
        Assert.Equal(["bold", "ul"], execs);
    }

    [Fact]
    public void The_reported_state_presses_the_buttons()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzRichTextEditor(), scripts);
        var created = scripts.Find(Script);
        Assert.Equal("false", r.Find("[data-command=bold]").GetAttribute("aria-pressed"));

        created.Callback("OnState", """[{"bold":true,"italic":false,"strike":false,"code":false,"block":"ol","link":null,"canUndo":true,"canRedo":false}]""");

        Assert.Equal("true", r.Find("[data-command=bold]").GetAttribute("aria-pressed"));
        Assert.Equal("false", r.Find("[data-command=italic]").GetAttribute("aria-pressed"));
        Assert.Equal("true", r.Find("[data-command=ol]").GetAttribute("aria-pressed"));
        Assert.Equal("false", r.Find("[data-command=ul]").GetAttribute("aria-pressed"));
        Assert.Null(r.Find("[data-command=undo]").GetAttribute("aria-disabled"));
        Assert.Equal("true", r.Find("[data-command=redo]").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Source_edits_flow_back_and_reach_the_surface()
    {
        var scripts = new FakeScripts();
        var markdown = new Signal<string>("Start");
        var mode = new Signal<RichTextMode>(RichTextMode.Source);
        using var r = TestHost.Render(new BzRichTextEditor { Markdown = markdown, Mode = mode }, scripts);
        var created = scripts.Find(Script);

        var source = r.Find("[data-slot=rich-text-source]");
        Assert.Equal("Start", source.Value);
        r.Input(source, "# Changed\n\n* item");

        Assert.Equal("# Changed\n\n* item", markdown.Value);
        var last = created.InvokedWith.Last(i => i.Method == "setDoc");
        Assert.Equal("# Changed\n\n- item\n", Markdown.Write(MdJson.Read(Arg(last.Args))));
    }

    [Fact]
    public void Split_shows_a_live_preview_and_the_mode_switch_hides_split_on_phones()
    {
        var scripts = new FakeScripts();
        var markdown = new Signal<string>("**Hi**");
        using var r = TestHost.Render(new BzRichTextEditor { Markdown = markdown, DefaultMode = RichTextMode.Split }, scripts);

        Assert.Equal("Hi", r.Find("[data-slot=rich-text-preview] strong").Text);
        markdown.Value = "*Bye*";
        Assert.Equal("Bye", r.Find("[data-slot=rich-text-preview] em").Text);

        // Two switches: Rich and Markdown below md, with Split from md up.
        var switches = r.FindAll("[data-slot=rich-text-mode] [data-slot=segmented-control]");
        Assert.Equal(2, switches.Count);
        Assert.Equal(2, switches[0].FindAll("[data-slot=segment]").Count);
        Assert.Contains("md:hidden", switches[0].Parent!.GetAttribute("class"));
        Assert.Equal(3, switches[1].FindAll("[data-slot=segment]").Count);
    }

    [Fact]
    public void Read_only_reaches_the_script_and_disables_the_tools()
    {
        var scripts = new FakeScripts();
        var readOnly = new Signal<bool>(true);
        using var r = TestHost.Render(new BzRichTextEditor { ReadOnly = new Prop<bool>(() => readOnly.Value) }, scripts);
        var created = scripts.Find(Script);

        Assert.Equal("false", r.Find("[data-slot=rich-text-content]").GetAttribute("contenteditable"));
        Assert.Equal("true", r.Find("[data-command=bold]").GetAttribute("aria-disabled"));

        readOnly.Value = false;

        var last = created.InvokedWith.Last(i => i.Method == "setReadOnly");
        Assert.False(BzJsonValue.Parse(last.Args)[0].AsBool());
        Assert.Null(r.Find("[data-command=bold]").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Methods_reach_the_script()
    {
        var scripts = new FakeScripts();
        var editor = new BzRichTextEditor();
        using var r = TestHost.Render(editor, scripts);
        var created = scripts.Find(Script);

        editor.AppendText("Hello ");
        editor.InsertMarkdown("**x**");
        editor.Exec(RichTextCommand.Heading2);
        editor.Focus();

        Assert.Equal("Hello ", Arg(created.InvokedWith.Single(i => i.Method == "insertText").Args));
        var inserted = MdJson.Read(Arg(created.InvokedWith.Single(i => i.Method == "insertDoc").Args));
        Assert.Equal("**x**\n", Markdown.Write(inserted));
        Assert.Equal("h2", Arg(created.InvokedWith.Last(i => i.Method == "exec").Args));
        Assert.Contains("focus", created.Invoked);
    }

    [Fact]
    public void Pasted_Markdown_goes_in_as_formatted_content()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzRichTextEditor(), scripts);
        var created = scripts.Find(Script);

        created.Callback("OnPasteMarkdown", new BzArgs().String("# Title\n\n- a").ToJson());

        var doc = MdJson.Read(Arg(created.InvokedWith.Single(i => i.Method == "insertDoc").Args));
        Assert.Equal("# Title\n\n- a\n", Markdown.Write(doc));
    }

    [Fact]
    public void Unmounting_disposes_the_script()
    {
        var scripts = new FakeScripts();
        var show = new Signal<bool>(true);
        using var r = TestHost.Render(new Host(() => When(() => show.Value, () => new BzRichTextEditor().Render())), scripts);
        Assert.Single(scripts.Live, c => c.Name == Script);

        show.Value = false;

        Assert.DoesNotContain(scripts.Live, c => c.Name == Script);
    }

    private sealed class Host(Func<Content> build) : Component
    {
        protected override Node Build() => Div(build());
    }
}
