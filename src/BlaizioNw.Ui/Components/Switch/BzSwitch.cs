using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Size of a <see cref="BzSwitch"/>, published as <c>data-size</c>.</summary>
public enum SwitchSize
{
    Default,
    Sm,

    /// <summary>Roomy enough for track and thumb icons.</summary>
    Lg,
}

/// <summary>
/// Styled switch: the track and its knob. Optional icons cross-fade with the state:
/// <see cref="CheckedIcon"/> / <see cref="UncheckedIcon"/> on the track,
/// <see cref="ThumbCheckedIcon"/> / <see cref="ThumbUncheckedIcon"/> inside the knob.
/// </summary>
public sealed class BzSwitch : Component
{
    public Signal<bool>? Checked { get; set; }

    public bool DefaultChecked { get; set; }

    public Action<bool>? OnCheckedChange { get; set; }

    public Prop<bool> Disabled { get; set; }

    public string? Name { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public SwitchSize Size { get; set; } = SwitchSize.Default;

    public StatusColor Color { get; set; } = StatusColor.Default;

    /// <summary>Track icon at the inline start, shown while checked.</summary>
    public Slot? CheckedIcon { get; set; }

    /// <summary>Track icon at the inline end, shown while unchecked.</summary>
    public Slot? UncheckedIcon { get; set; }

    /// <summary>Icon inside the knob while checked.</summary>
    public Slot? ThumbCheckedIcon { get; set; }

    /// <summary>Icon inside the knob while unchecked.</summary>
    public Slot? ThumbUncheckedIcon { get; set; }

    private const string TrackClasses =
        "bz-switch peer group/switch relative inline-flex items-center transition-all outline-none " +
        "after:absolute after:-inset-x-3 after:-inset-y-2 data-disabled:cursor-not-allowed data-disabled:opacity-50";

    private const string ThumbClasses =
        "bz-switch-thumb group/thumb pointer-events-none grid place-items-center ring-0 transition-transform " +
        "*:[grid-area:1/1]";

    private const string TrackIconClasses =
        "bz-switch-icon pointer-events-none absolute inline-flex items-center justify-center " +
        "scale-50 opacity-0 transition-[opacity,scale] duration-200";

    private const string ThumbIconClasses =
        "bz-switch-thumb-icon pointer-events-none inline-flex items-center justify-center " +
        "scale-50 opacity-0 transition-[opacity,scale,rotate] duration-200";

    protected override Node Build()
    {
        var (checkedIcon, uncheckedIcon, thumbChecked, thumbUnchecked) = (CheckedIcon, UncheckedIcon, ThumbCheckedIcon, ThumbUncheckedIcon);
        return new BaseSwitch
        {
            Checked = Checked,
            DefaultChecked = DefaultChecked,
            OnCheckedChange = OnCheckedChange,
            Disabled = Disabled,
            Name = Name,
            AriaLabel = AriaLabel,
            AriaLabelledBy = AriaLabelledBy,
            Attributes =
            [
                Attr("data-slot", "switch"),
                Attr("data-size", Size switch { SwitchSize.Sm => "sm", SwitchSize.Lg => "lg", _ => "default" }),
                Color.ToAttribute() is { } color ? Attr("data-color", color) : Spread(),
                Class(TrackClasses),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                checkedIcon is null
                    ? Spread()
                    : Span(
                        Attr("aria-hidden", "true"),
                        Attr("data-slot", "switch-checked-icon"),
                        Class(TrackIconClasses + " start-0.5 text-primary-foreground group-data-[state=checked]/switch:scale-100 group-data-[state=checked]/switch:opacity-100"),
                        checkedIcon),
                uncheckedIcon is null
                    ? Spread()
                    : Span(
                        Attr("aria-hidden", "true"),
                        Attr("data-slot", "switch-unchecked-icon"),
                        Class(TrackIconClasses + " end-0.5 text-muted-foreground group-data-[state=unchecked]/switch:scale-100 group-data-[state=unchecked]/switch:opacity-100"),
                        uncheckedIcon),
            }),
            // Rendered after the track icons, so it covers whichever one it is parked over.
            Thumb = new Slot<SwitchContext>(ctx => Span(
                Attr("data-slot", "switch-thumb"),
                Attr("data-state", () => ctx.Checked ? "checked" : "unchecked"),
                Attr("data-disabled", () => ctx.Disabled ? "" : null),
                Class(ThumbClasses),
                thumbChecked is null
                    ? Spread()
                    : Span(
                        Attr("aria-hidden", "true"),
                        Attr("data-slot", "switch-thumb-checked-icon"),
                        Class(ThumbIconClasses + " -rotate-90 group-data-[state=checked]/thumb:rotate-0 group-data-[state=checked]/thumb:scale-100 group-data-[state=checked]/thumb:opacity-100"),
                        thumbChecked),
                thumbUnchecked is null
                    ? Spread()
                    : Span(
                        Attr("aria-hidden", "true"),
                        Attr("data-slot", "switch-thumb-unchecked-icon"),
                        Class(ThumbIconClasses + " rotate-90 group-data-[state=unchecked]/thumb:rotate-0 group-data-[state=unchecked]/thumb:scale-100 group-data-[state=unchecked]/thumb:opacity-100"),
                        thumbUnchecked))),
        }.Render();
    }
}
