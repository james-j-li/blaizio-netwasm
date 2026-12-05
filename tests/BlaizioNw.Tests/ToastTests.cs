using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class ToastTests
{
    private static (TestRenderer r, FakeScripts scripts, IToastService toast) Render()
    {
        var scripts = new FakeScripts();
        var store = new ToastStore();
        var toast = new ToastService(store);
        var services = new Services().Add<IBzScripts>(scripts).Add(store).Add<IToastService>(toast);
        var r = TestRenderer.Render(new BzToastProvider(), services);
        return (r, scripts, toast);
    }

    [Fact]
    public void A_toast_is_rendered_with_its_data_contract_and_the_engine_is_synced()
    {
        var (r, scripts, toast) = Render();
        using (r)
        {
            var engine = scripts.Find("toast.createToaster");
            var syncs = engine.Invoked.Count(m => m == "sync");

            toast.Success("Saved", new ToastOptions { Description = "All good" });

            var li = r.Find("[data-bz-toast]");
            Assert.Equal("success", li.GetAttribute("data-bz-toast-type"));
            Assert.Equal("4000", li.GetAttribute("data-bz-toast-duration"));
            Assert.Equal("bottom", r.Find("ol[data-bz-toaster]").GetAttribute("data-y-position"));
            Assert.Equal("Saved", r.Find(".bz-toast-title").Text);
            Assert.Equal("All good", r.Find(".bz-toast-description").Text);
            Assert.Equal("polite", r.Find("section").GetAttribute("aria-live"));
            Assert.True(engine.Invoked.Count(m => m == "sync") > syncs);
        }
    }

    [Fact]
    public void Showing_with_an_existing_id_updates_the_toast_in_place()
    {
        var (r, _, toast) = Render();
        using (r)
        {
            var id = toast.Loading("Uploading");
            Assert.Equal("infinity", r.Find("[data-bz-toast]").GetAttribute("data-bz-toast-duration"));
            Assert.NotEmpty(r.FindAll(".bz-toast-spinner"));

            toast.Success("Uploaded", new ToastOptions { Id = id });

            var li = Assert.Single(r.FindAll("[data-bz-toast]"));
            Assert.Equal("success", li.GetAttribute("data-bz-toast-type"));
            Assert.Equal("1", li.GetAttribute("data-bz-toast-revision"));
            Assert.Equal("Uploaded", r.Find(".bz-toast-title").Text);
            Assert.Empty(r.FindAll(".bz-toast-spinner"));
        }
    }

    [Fact]
    public void A_dismissed_toast_stays_for_its_exit_until_the_engine_reports_it_removed()
    {
        var (r, scripts, toast) = Render();
        using (r)
        {
            var dismissed = 0;
            var id = toast.Show("Hi", new ToastOptions { OnDismiss = () => dismissed++ });

            toast.Dismiss(id);
            Assert.Equal("true", r.Find("[data-bz-toast]").GetAttribute("data-bz-toast-dismiss"));

            scripts.Find("toast.createToaster").Callback("Remove", $"[\"{id}\",false]");

            Assert.Empty(r.FindAll("[data-bz-toast]"));
            Assert.Equal(1, dismissed);
        }
    }

    [Fact]
    public void The_action_runs_then_dismisses_and_another_corner_opens_its_own_stack()
    {
        var (r, _, toast) = Render();
        using (r)
        {
            var ran = 0;
            toast.Show("Archived", new ToastOptions { Action = new ToastAction("Undo", () => ran++) });
            toast.Info("Up here", new ToastOptions { Position = ToastPosition.TopCenter });

            Assert.Equal(2, r.FindAll("ol[data-bz-toaster]").Count);

            r.Click(r.Find("[data-action]"));

            Assert.Equal(1, ran);
            Assert.Equal("true", r.Find("[data-bz-toast-type=normal]").GetAttribute("data-bz-toast-dismiss"));
        }
    }
}
