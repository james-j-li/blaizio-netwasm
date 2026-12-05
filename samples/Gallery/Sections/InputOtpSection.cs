using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class InputOtpSection
{
    public const string Title = "Input OTP";

    public static Node Build()
    {
        var code = new Signal<string>("");
        var completed = new Signal<string>("");
        return Div(Class("row"),
            new BzInputOtp
            {
                Value = code,
                MaxLength = 6,
                Pattern = InputOtpPatterns.Digits,
                AriaLabel = "One-time code",
                OnComplete = c => completed.Value = c,
                Attributes = [Id("otp")],
                ChildContent = new Slot(() => new Content[] {
                    new BzInputOtpGroup { ChildContent = new Slot(() => Slots(0, 3)) },
                    new BzInputOtpSeparator(),
                    new BzInputOtpGroup { ChildContent = new Slot(() => Slots(3, 3)) } }),
            },
            P(Id("otp-echo"), Style("font-size:.8125rem;margin:0"), Text(() => completed.Value.Length > 0 ? "Complete: " + completed.Value : "Code: " + code.Value)),
            new BzInputOtp
            {
                MaxLength = 4,
                Mask = true,
                DefaultValue = "12",
                AriaLabel = "PIN",
                ChildContent = new Slot(() => new BzInputOtpGroup { ChildContent = new Slot(() => Slots(0, 4)) }),
            });
    }

    private static Content[] Slots(int start, int count)
    {
        var slots = new Content[count];
        for (var i = 0; i < count; i++)
        {
            slots[i] = new BzInputOtpSlot { Index = start + i };
        }

        return slots;
    }
}
