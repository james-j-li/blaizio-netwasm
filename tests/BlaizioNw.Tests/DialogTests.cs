using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class DialogTests
{
    private static (TestRenderer r, FakeScripts scripts, Signal<bool> open) Render(bool preventDismiss = false, Action<bool>? onChange = null)
    {
        var scripts = new FakeScripts();
        var open = new Signal<bool>(false);
        var app = new BaseDialog
        {
            Open = open,
            PreventDismiss = preventDismiss,
            OnOpenChange = onChange,
            ChildContent = new Slot(() => new Content[]
            {
                new BaseDialogTrigger { Attributes = [Id("t")], ChildContent = new Slot(() => "Open") },
                new BaseDialogContent
                {
                    Inline = true,
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BaseDialogTitle { ChildContent = new Slot(() => "Title") },
                        new BaseDialogClose { Attributes = [Id("x")], ChildContent = new Slot(() => "Close") },
                    }),
                },
            }),
        };
        return (TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts)), scripts, open);
    }

    [Fact]
    public void The_trigger_opens_a_labelled_dialog_and_says_so()
    {
        var (r, _, open) = Render();
        using (r)
        {
            Assert.Equal("false", r.Find("#t").GetAttribute("aria-expanded"));
            Assert.Empty(r.FindAll("[role=dialog]"));

            r.Click(r.Find("#t"));

            Assert.True(open.Value);
            var dialog = r.Find("[role=dialog]");
            Assert.Equal("true", r.Find("#t").GetAttribute("aria-expanded"));
            Assert.Equal(dialog.GetAttribute("id"), r.Find("#t").GetAttribute("aria-controls"));
            Assert.Equal("Title", r.Find("#" + dialog.GetAttribute("aria-labelledby")).Text);
            Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        }
    }

    [Fact]
    public void A_modal_dialog_traps_focus_locks_scroll_and_listens_for_escape_while_open()
    {
        var (r, scripts, open) = Render();
        using (r)
        {
            open.Value = true;

            Assert.Contains(scripts.Live, c => c.Name == "focusScope.createFocusScope");
            Assert.Contains("scrollLock.lock", scripts.Calls);

            scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");

            Assert.False(open.Value);
            Assert.Empty(scripts.Live);
            Assert.Contains("scrollLock.unlock", scripts.Calls);
        }
    }

    [Fact]
    public void A_locked_dialog_ignores_escape_but_its_close_button_still_closes_it()
    {
        var changes = new List<bool>();
        var (r, scripts, open) = Render(preventDismiss: true, onChange: changes.Add);
        using (r)
        {
            r.Click(r.Find("#t"));
            scripts.Find("dismissableLayer.createDismissableLayer").Callback("OnDismissRequested");
            Assert.True(open.Value);

            r.Click(r.Find("#x"));

            Assert.False(open.Value);
            Assert.Equal([true, false], changes);
        }
    }
}
