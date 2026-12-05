using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class InputOtpTests
{
    private static (TestRenderer r, FakeScripts scripts) Render(Component c)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(c, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    private static BzInputOtp Otp(Signal<string> value, Action<string>? complete = null, bool mask = false) => new()
    {
        Value = value,
        MaxLength = 4,
        Mask = mask,
        OnComplete = complete,
        Pattern = InputOtpPatterns.Digits,
        InputAttributes = [Id("code"), Attr("aria-invalid", "true")],
        ChildContent = new Slot(() => new BzInputOtpGroup
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzInputOtpSlot { Index = 0 }, new BzInputOtpSlot { Index = 1 },
                new BzInputOtpSlot { Index = 2 }, new BzInputOtpSlot { Index = 3 },
            }),
        }),
    };

    [Fact]
    public void An_otp_shows_each_character_in_its_slot_and_completes_once()
    {
        var value = new Signal<string>("");
        var completed = new List<string>();
        var (r, scripts) = Render(Otp(value, completed.Add));
        using (r)
        {
            var input = r.Find("input[data-input-otp]");
            Assert.Equal("code", input.GetAttribute("id"));
            Assert.Equal("true", input.GetAttribute("aria-invalid"));
            Assert.Equal("4", input.GetAttribute("maxlength"));
            Assert.Equal("one-time-code", input.GetAttribute("autocomplete"));
            var otp = scripts.Find("inputOtp.createInputOtp");

            otp.Callback("OnChange", """["12"]""");
            var slots = r.FindAll("[data-slot=input-otp-slot]");
            Assert.Equal(["1", "2", "", ""], slots.Select(s => s.Text));
            Assert.Empty(completed);

            otp.Callback("OnChange", """["1234"]""");
            otp.Callback("OnChange", """["1234"]""");
            Assert.Equal("1234", value.Value);
            Assert.Equal(["1234"], completed);
        }
    }

    [Fact]
    public void The_slot_under_the_caret_is_active_and_an_empty_one_shows_the_caret()
    {
        var value = new Signal<string>("12");
        var (r, scripts) = Render(Otp(value));
        using (r)
        {
            var otp = scripts.Find("inputOtp.createInputOtp");
            Assert.Empty(r.FindAll("[data-active=true]"));

            otp.Callback("OnFocus", "[2, 2]");
            var slots = r.FindAll("[data-slot=input-otp-slot]");
            Assert.Equal(["false", "false", "true", "false"], slots.Select(s => s.GetAttribute("data-active")));
            Assert.Single(slots[2].FindAll(".animate-caret-blink"));

            otp.Callback("OnSelectionChange", "[0, 1]");
            Assert.Equal("true", r.FindAll("[data-slot=input-otp-slot]")[0].GetAttribute("data-active"));
            Assert.Empty(r.FindAll(".animate-caret-blink"));

            otp.Callback("OnBlur");
            Assert.Empty(r.FindAll("[data-active=true]"));
        }
    }

    [Fact]
    public void A_masked_otp_hides_the_characters_but_keeps_the_value()
    {
        var value = new Signal<string>("98");
        var (r, _) = Render(Otp(value, mask: true));
        using (r)
        {
            Assert.Equal(["•", "•", "", ""], r.FindAll("[data-slot=input-otp-slot]").Select(s => s.Text));
            Assert.Equal("98", r.Find("input").Value);
        }
    }

}
