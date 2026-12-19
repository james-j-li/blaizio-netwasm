using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Server;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

/// <summary>
/// The library on a server: each render has its own runtime state (NwUi.Server), so state the
/// library keeps behind the scenes must be per render, or the second render throws (a signal owned
/// by another render) or shows the first one's state.
/// </summary>
public class ServerRenderTests
{
    private sealed class Page : Component
    {
        protected override Node Build()
        {
            var theme = ThemeService.Current;
            var toasts = ToastStore.Shared;
            var message = new ChatMessage(ChatRole.User, "hi");
            return Div(
                Span(Id("theme"), Text(() => theme.Theme.Value ?? "unknown")),
                Span(Id("toasts"), Text(() => toasts.Version.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))),
                Span(Id("message"), message.Id),
                new BzThemeToggle(),
                new BzButton { ChildContent = new Slot(() => "Go") });
        }
    }

    private static Task<ServerRenderResult> Render() => ServerRenderer.RenderAsync(() => new Page(), new ServerRenderOptions { Path = "/" });

    [Fact]
    public async Task Renders_one_after_another_do_not_share_signals_or_ids()
    {
        var first = await Render();
        var second = await Render();

        Assert.True(first.Rendered);
        Assert.True(second.Rendered);
        Assert.Equal(first.Html, second.Html);
        Assert.Contains("msg-1", second.Html);
        Assert.Contains(">unknown<", second.Html);
    }

    [Fact]
    public async Task Readings_set_during_a_render_stay_in_that_render()
    {
        Func<string, string?> cookie = _ => "from-request";
        var seen = new List<string?>();
        await ServerRenderer.RenderAsync(
            () => new Probe(() =>
            {
                BrowserReadings.Cookie = cookie;
                seen.Add(BrowserReadings.Cookie?.Invoke("x"));
            }),
            new ServerRenderOptions { Path = "/" });
        await ServerRenderer.RenderAsync(() => new Probe(() => seen.Add(BrowserReadings.Cookie?.Invoke("x"))), new ServerRenderOptions { Path = "/" });

        Assert.Equal(["from-request", null], seen);
    }

    private sealed class Probe(Action run) : Component
    {
        protected override Node Build()
        {
            run();
            return Div("ok");
        }
    }
}
