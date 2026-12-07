// Not in upstream Blaizio: progress through a multi-step flow (onboarding, checkout, a deploy
// wizard). Done steps show a check, the current one is ringed in the primary colour.
using System;
using System.Linq;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>One step of a <see cref="BzStepper"/>.</summary>
public sealed record StepperStep(string Title, string? Description = null);

/// <summary>
/// A numbered row (or column) of steps with the one at <see cref="Current"/> (0-based) marked as
/// the current step and those before it done. With <see cref="OnStepClick"/>, done steps are buttons
/// that go back to them.
/// </summary>
public sealed class BzStepper : Component
{
    public StepperStep[] Steps { get; set; } = [];

    public Prop<int> Current { get; set; }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public Action<int>? OnStepClick { get; set; }

    protected override Node Build()
    {
        var (steps, current, onClick) = (Steps, Current, OnStepClick);
        var vertical = Orientation == Orientation.Vertical;
        string State(int i) => i < current.Value ? "complete" : i == current.Value ? "current" : "upcoming";

        return El("ol",
            Attr("data-slot", "stepper"),
            Attr("data-orientation", vertical ? "vertical" : "horizontal"),
            Primitive.Splat(Attributes, vertical ? "bz-stepper m-0 flex list-none flex-col p-0" : "bz-stepper m-0 flex w-full list-none items-start p-0"),
            Spread(steps.Select((step, i) =>
            {
                var last = i == steps.Length - 1;
                Content marker = Span(
                    Attr("data-slot", "stepper-marker"),
                    Class(() => "relative z-10 flex size-7 shrink-0 items-center justify-center rounded-full border text-xs font-semibold tabular-nums transition-colors " + State(i) switch
                    {
                        "complete" => "border-primary bg-primary text-primary-foreground",
                        "current" => "border-primary bg-background text-primary ring-4 ring-primary/15",
                        _ => "border-border bg-background text-muted-foreground",
                    }),
                    When(() => State(i) == "complete",
                        () => new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-3.5")] }.Render(),
                        () => Span((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))));
                Content text = Div(Class(vertical ? "flex min-w-0 flex-col gap-0.5 pb-6" : "mt-2 flex min-w-0 flex-col items-center gap-0.5 px-2 text-center"),
                    Span(Class(() => "text-sm font-medium " + (State(i) == "upcoming" ? "text-muted-foreground" : "text-foreground")), step.Title),
                    step.Description is null ? Spread() : Span(Class("text-xs text-muted-foreground"), step.Description));
                Content connector = last
                    ? Spread()
                    : Span(Attr("aria-hidden", "true"), Class(() => (vertical
                        ? "absolute start-3.5 top-7 bottom-0 w-px -translate-x-1/2 rtl:translate-x-1/2 "
                        : "absolute top-3.5 start-[calc(50%+1.25rem)] end-[calc(-50%+1.25rem)] h-px ") +
                        (i < current.Value ? "bg-primary" : "bg-border")));
                Content head = onClick is not null
                    ? Button(Attr("type", "button"), Attr("data-slot", "stepper-trigger"), Class("rounded-full p-0 outline-none focus-visible:ring-2 focus-visible:ring-ring/50 disabled:cursor-default"),
                        Attr("disabled", () => State(i) == "complete" ? null : ""),
                        Attr("aria-label", "Go to step " + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + step.Title),
                        On("click", () => onClick(i)), marker)
                    : marker;
                return (Content)Li(
                    Attr("data-slot", "stepper-step"),
                    Attr("data-state", () => State(i)),
                    Attr("aria-current", () => State(i) == "current" ? "step" : null),
                    Class(vertical ? "relative flex gap-3" : "relative flex flex-1 flex-col items-center"),
                    connector,
                    head,
                    text);
            }).ToArray()));
    }
}
