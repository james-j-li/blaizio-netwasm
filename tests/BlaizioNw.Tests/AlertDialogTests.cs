using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class AlertDialogTests
{
    [Fact]
    public void It_is_an_alertdialog_the_backdrop_does_not_close_and_the_action_runs_then_closes()
    {
        var open = new Signal<bool>(false);
        var ran = 0;
        var app = new BzAlertDialog
        {
            Open = open,
            ChildContent = new Slot(() => new Content[]
            {
                new BzAlertDialogTrigger { Attributes = [Id("t")], ChildContent = new Slot(() => "Delete") },
                new BzAlertDialogContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzAlertDialogTitle { ChildContent = new Slot(() => "Sure?") },
                        new BzAlertDialogCancel { Attributes = [Id("cancel")], ChildContent = new Slot(() => "Cancel") },
                        new BzAlertDialogAction { Attributes = [Id("ok")], OnClick = () => ran++, ChildContent = new Slot(() => "Continue") },
                    }),
                },
            }),
        };
        using var r = TestRenderer.Render(app, new Services().Add<IBzScripts>(new FakeScripts()));

        r.Click(r.Find("#t"));
        var dialog = r.Find("[role=alertdialog]");
        Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        Assert.Equal("Sure?", r.Find("#" + dialog.GetAttribute("aria-labelledby")).Text);

        var overlay = r.Find("[data-slot=alert-dialog-overlay]");
        r.Dispatch(overlay, new DomEvent("pointerdown"));
        Assert.True(open.Value);

        r.Click(r.Find("#ok"));
        Assert.Equal(1, ran);
        Assert.False(open.Value);
        Assert.Empty(r.FindAll("[role=alertdialog]"));

        open.Value = true;
        r.Click(r.Find("#cancel"));
        Assert.False(open.Value);
        Assert.Equal(1, ran);
    }
}
