using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class PromptInputSection
{
    public const string Title = "Prompt input";

    public static Node Build()
    {
        var sent = new Signal<string>("Nothing sent yet.");
        var busy = new Signal<bool>(false);
        var model = new Signal<string>("Fast");
        return Div(Style("display:flex;flex-direction:column;gap:.75rem;width:36rem;max-width:100%"),
            new BzPromptInput
            {
                Attributes = [Id("prompt-input")],
                Placeholder = "Message the assistant",
                Busy = new Prop<bool>(() => busy.Value),
                Accept = "image/*,.pdf,.txt,.md",
                MaxFiles = 3,
                OnSubmit = p =>
                {
                    sent.Value = "Sent \"" + p.Text + "\"" + (p.Attachments.Count > 0 ? " with " + p.Attachments.Count + " file(s)" : "") + ".";
                    busy.Value = true;
                },
                OnStop = () =>
                {
                    busy.Value = false;
                    sent.Value = "Stopped.";
                },
                Toolbar = new Slot(() => new BzButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("prompt-model"), Class("text-muted-foreground")],
                    OnClick = () => model.Value = model.Peek() == "Fast" ? "Thorough" : "Fast",
                    ChildContent = new Slot(() => Text(() => "Model: " + model.Value)),
                }),
            },
            P(Id("prompt-sent"), Class("text-sm text-muted-foreground"), Text(() => sent.Value)));
    }
}
