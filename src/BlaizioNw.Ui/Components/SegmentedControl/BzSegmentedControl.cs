// Not in upstream Blaizio: the compact view switcher of product UIs (List / Board / Timeline,
// Day / Week / Month): one choice from a few, as a radio group drawn as joined segments.
using System;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>One choice of a <see cref="BzSegmentedControl"/>. With an icon and no label, give it a <see cref="AriaLabel"/>.</summary>
public sealed record Segment(string Value, string? Label = null, Icon? Icon = null)
{
    public string? AriaLabel { get; init; }
}

/// <summary>
/// One of a few options, picked from joined segments (a <c>radiogroup</c>): click a segment, or move
/// with the arrow keys, Home and End. The selected one is raised on a card-coloured thumb.
/// </summary>
public sealed class BzSegmentedControl : Component
{
    public Segment[] Options { get; set; } = [];

    public Signal<string>? Value { get; set; }

    public Action<string>? OnValueChange { get; set; }

    /// <summary>The accessible name of the group.</summary>
    public string Label { get; set; } = "View";

    public bool Small { get; set; }

    protected override Node Build()
    {
        var options = Options;
        var value = Value ?? new Signal<string>(options.Length > 0 ? options[0].Value : "");
        var onChange = OnValueChange;
        var buttons = new Element[options.Length];

        void Select(int index, bool focus)
        {
            if (index < 0 || index >= options.Length)
            {
                return;
            }

            if (value.Peek() != options[index].Value)
            {
                value.Value = options[index].Value;
                onChange?.Invoke(options[index].Value);
            }

            if (focus)
            {
                buttons[index]?.Focus();
            }
        }

        int CurrentIndex() => Math.Max(0, Array.FindIndex(options, o => o.Value == value.Peek()));

        var height = Small ? "h-7" : "h-8";
        var segment =
            "inline-flex items-center justify-center gap-1.5 rounded-[calc(var(--radius)*0.6)] px-2.5 text-sm font-medium text-muted-foreground outline-none " +
            "transition-[color,background-color,box-shadow] hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 " +
            "aria-checked:bg-card aria-checked:text-foreground aria-checked:shadow-sm [&_svg]:size-4 [&_svg]:shrink-0 " + (Small ? "h-6 text-xs" : "h-7");

        return Div(
            Attr("data-slot", "segmented-control"),
            Attr("role", "radiogroup"),
            Attr("aria-label", Label),
            Primitive.Splat(Attributes, "bz-segmented-control inline-flex items-center gap-0.5 rounded-md bg-muted p-0.5 " + height),
            On("keydown", e =>
            {
                var i = CurrentIndex();
                switch (e.Key)
                {
                    case "ArrowRight":
                    case "ArrowDown":
                        Select((i + 1) % options.Length, true);
                        break;
                    case "ArrowLeft":
                    case "ArrowUp":
                        Select((i - 1 + options.Length) % options.Length, true);
                        break;
                    case "Home":
                        Select(0, true);
                        break;
                    case "End":
                        Select(options.Length - 1, true);
                        break;
                }
            }),
            Spread(options.Select((option, i) =>
            {
                var button = Button(
                    Attr("type", "button"),
                    Attr("role", "radio"),
                    Attr("data-slot", "segment"),
                    Attr("data-value", option.Value),
                    Attr("aria-checked", () => value.Value == option.Value ? "true" : "false"),
                    Attr("tabindex", () => value.Value == option.Value ? "0" : "-1"),
                    option.AriaLabel is null ? Spread() : Attr("aria-label", option.AriaLabel),
                    Class(segment),
                    On("click", () => Select(i, false)),
                    option.Icon is { } icon ? new BzIcon { Icon = icon }.Render() : Spread(),
                    option.Label is null ? Spread() : Span(option.Label));
                buttons[i] = button;
                return (Content)button;
            }).ToArray()));
    }
}
