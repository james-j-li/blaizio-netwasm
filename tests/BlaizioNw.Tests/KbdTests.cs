using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class KbdTests
{
    [Theory]
    [InlineData("mod+k", "windows", "Ctrl+K")]
    [InlineData("mod+shift+k", "mac", "⌘⇧K")]
    [InlineData("meta+arrowup", "linux", "Super+↑")]
    [InlineData("esc", "windows", "Esc")]
    public void Kbd_labels_a_combo_for_the_platform(string combo, string platform, string label) =>
        Assert.Equal(label, BzKbd.FormatCombo(combo, platform));

    [Fact]
    public void Kbd_with_a_trigger_binds_the_hotkey_while_it_lives()
    {
        var fired = 0;
        var scripts = new FakeScripts();
        using (var r = TestRenderer.Render(new BzKbd { Key = "mod+k", OnTrigger = () => fired++ }, new Services().Add<IBzScripts>(scripts)))
        {
            Assert.Equal("Ctrl+K", r.Find("kbd").Text);
            Assert.Equal("mod+k", r.Find("kbd").GetAttribute("title"));
            scripts.Find("hotkeys.createHotkey").Callback("OnHotkey");
            Assert.Equal(1, fired);
        }
        Assert.Empty(scripts.Live);
    }

    [Fact]
    public void Kbd_relabels_itself_for_the_platform_the_script_reports()
    {
        var scripts = new FakeScripts { HoldAnswers = true };
        scripts.Answer("hotkeys.getPlatform", "\"mac\"");
        using var r = TestHost.Render(new BzKbd { Key = "mod+shift+k" }, scripts);
        Assert.Equal("Ctrl+Shift+K", r.Find("kbd").Text);
        Assert.Contains("hotkeys.getPlatform", scripts.Calls);
        scripts.Release();
        Assert.Equal("⌘⇧K", r.Find("kbd").Text);
    }

    [Fact]
    public void Kbd_with_its_own_content_does_not_ask_for_the_platform()
    {
        var scripts = new FakeScripts();
        using var r = TestHost.Render(new BzKbd { Key = "mod+k", ChildContent = new Slot(() => "Cmd K") }, scripts);
        Assert.Equal("Cmd K", r.Find("kbd").Text);
        Assert.DoesNotContain("hotkeys.getPlatform", scripts.Calls);
    }
}
