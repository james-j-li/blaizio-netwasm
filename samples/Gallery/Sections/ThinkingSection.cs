using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ThinkingSection
{
    public const string Title = "Thinking";

    private const string Answer = "Signals update only what reads them, so a reply that streams in redraws one text node, not the transcript.";

    public static Node Build()
    {
        var text = new Signal<string>("");
        var streaming = new Signal<bool>(false);
        CancellationTokenSource? run = null;

        async Task Stream(CancellationToken ct)
        {
            text.Value = "";
            streaming.Value = true;
            try
            {
                foreach (var word in Answer.Split(' '))
                {
                    await Task.Delay(80, ct);
                    text.Value = text.Peek() + word + " ";
                }
            }
            catch (OperationCanceledException)
            {
            }

            streaming.Value = false;
        }

        return Div(Style("display:flex;flex-direction:column;gap:1.25rem;max-width:32rem"),
            new BzThinking { Attributes = [Id("thinking")] },
            new BzThinking { Label = "Searching the docs" },
            new BzReasoning
            {
                Attributes = [Id("reasoning")],
                Text = "The person asks why streaming is cheap. NetWasm.UI is fine-grained: each signal knows its readers. So only the reply's text node changes.",
            },
            Div(Style("display:flex;flex-direction:column;gap:.5rem"),
                new BzStreamingText
                {
                    Attributes = [Id("streaming-text"), Class("text-sm")],
                    Text = new Prop<string>(() => text.Value),
                    Streaming = new Prop<bool>(() => streaming.Value),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("streaming-start"), Style("align-self:flex-start")],
                    OnClick = () =>
                    {
                        run?.Cancel();
                        run = new CancellationTokenSource();
                        _ = Stream(run.Token);
                    },
                    ChildContent = new Slot(() => "Stream a reply"),
                }));
    }
}
