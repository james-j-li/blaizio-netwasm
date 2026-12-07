using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class StatusSection
{
    public const string Title = "Status";

    public static Node Build() => Div(Class("flex flex-col gap-4"),
        Div(Class("flex flex-wrap items-center gap-5"),
            new BzStatus { Tone = StatusTone.Success, Label = "Ready" },
            new BzStatus { Tone = StatusTone.Info, Label = "Building", Pulse = true },
            new BzStatus { Tone = StatusTone.Warning, Label = "Queued" },
            new BzStatus { Tone = StatusTone.Danger, Label = "Failed" },
            new BzStatus { Label = "Canceled" }),
        Div(Class("flex flex-wrap items-center gap-2"),
            new BzStatus { Soft = true, Tone = StatusTone.Success, Label = "Operational" },
            new BzStatus { Soft = true, Tone = StatusTone.Warning, Label = "Degraded" },
            new BzStatus { Soft = true, Tone = StatusTone.Primary, Label = "In review", Pulse = true }));
}
