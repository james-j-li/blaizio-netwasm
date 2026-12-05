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
}
