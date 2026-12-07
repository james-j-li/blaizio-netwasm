using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class StepperSection
{
    public const string Title = "Stepper";

    private static readonly StepperStep[] Steps =
    [
        new("Account", "Your details"),
        new("Workspace", "Name and URL"),
        new("Invite", "Bring your team"),
        new("Done"),
    ];

    public static Node Build()
    {
        var current = new Signal<int>(1);
        return Div(Class("flex flex-col gap-6"),
            new BzStepper { Steps = Steps, Current = current, OnStepClick = i => current.Value = i, Attributes = [Id("stepper")] },
            Div(Class("flex gap-2"),
                new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Sm, Attributes = [Id("stepper-back")], OnClick = () => current.Value = Math.Max(0, current.Value - 1), ChildContent = new Slot(() => "Back") },
                new BzButton { Size = ButtonSize.Sm, Attributes = [Id("stepper-next")], OnClick = () => current.Value = Math.Min(Steps.Length - 1, current.Value + 1), ChildContent = new Slot(() => "Continue") }),
            Div(Class("max-w-xs"),
                new BzStepper { Steps = Steps, Current = current, Orientation = Orientation.Vertical }));
    }
}
