// Port of Blaizio.Ui/Components/Carousel (BzCarousel, BzCarouselContent, BzCarouselItem,
// BzCarouselPrevious, BzCarouselNext, BzCarouselDots, BzCarouselPlayPause).
using System;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled carousel root: a relatively positioned region the controls and dots are pinned to.
/// Compose <see cref="BzCarouselContent"/> (with <see cref="BzCarouselItem"/> slides) and the controls inside.
/// </summary>
public sealed class BzCarousel : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    public bool Loop { get; set; }

    public int AutoplayInterval { get; set; }

    public Action<bool>? OnPlayingChange { get; set; }

    public Signal<int>? SelectedIndex { get; set; }

    public int DefaultSelectedIndex { get; set; }

    public Action<int>? OnSelectedIndexChange { get; set; }

    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public string RoleDescription { get; set; } = "carousel";

    public string SlideRoleDescription { get; set; } = "slide";

    public Func<CarouselSlidePosition, string>? SlideAriaLabel { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseCarousel
    {
        Orientation = Orientation,
        Loop = Loop,
        AutoplayInterval = AutoplayInterval,
        OnPlayingChange = OnPlayingChange,
        SelectedIndex = SelectedIndex,
        DefaultSelectedIndex = DefaultSelectedIndex,
        OnSelectedIndexChange = OnSelectedIndexChange,
        AriaLabel = AriaLabel,
        AriaLabelledBy = AriaLabelledBy,
        RoleDescription = RoleDescription,
        SlideRoleDescription = SlideRoleDescription,
        SlideAriaLabel = SlideAriaLabel,
        Attributes = [Class("bz-carousel relative"), Splat(Attributes)],
        ChildContent = ChildContent,
    }.Render();
}

/// <summary>The slides' scroll viewport, its scrollbar hidden. A vertical carousel needs a height (a class such as <c>h-64</c>).</summary>
public sealed class BzCarouselContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var horizontal = CarouselContext.Current.IsHorizontal;
        return new BaseCarouselContent
        {
            Attributes =
            [
                Class(horizontal
                    ? "bz-carousel-content flex snap-mandatory scroll-smooth scrollbar-none snap-x overflow-x-auto overflow-y-hidden"
                    : "bz-carousel-content flex snap-mandatory scroll-smooth scrollbar-none snap-y flex-col overflow-y-auto overflow-x-hidden"),
                Splat(Attributes),
            ],
            ChildContent = ChildContent,
        }.Render();
    }
}

/// <summary>A slide, full width by default; set a basis (<c>basis-1/2</c>) to show several.</summary>
public sealed class BzCarouselItem : Component
{
    public string? AriaLabel { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var horizontal = CarouselContext.Current.IsHorizontal;
        return new BaseCarouselItem
        {
            AriaLabel = AriaLabel,
            Attributes =
            [
                Class(horizontal
                    ? "bz-carousel-item min-w-0 shrink-0 grow-0 basis-full snap-start px-2"
                    : "bz-carousel-item min-w-0 shrink-0 grow-0 basis-full snap-start py-2"),
                Splat(Attributes),
            ],
            ChildContent = ChildContent,
        }.Render();
    }
}

/// <summary>Previous-slide control, pinned to the leading edge; disabled at the start unless the carousel loops.</summary>
public sealed class BzCarouselPrevious : Component
{
    public string AriaLabel { get; set; } = "Previous slide";

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        var horizontal = ctx.IsHorizontal;
        return new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Icon,
            Disabled = new Prop<bool>(() => !ctx.CanScrollPrev.Value),
            OnClick = ctx.ScrollPrev,
            Attributes =
            [
                Class(horizontal
                    ? "bz-carousel-previous absolute z-10 size-8 top-1/2 -start-12 -translate-y-1/2"
                    : "bz-carousel-previous absolute z-10 size-8 start-1/2 -top-12 -translate-x-1/2 rotate-90"),
                Attr("aria-label", AriaLabel),
                Splat(Attributes),
            ],
            // Mirrored under RTL so "previous" still points toward the start.
            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ArrowLeft, Attributes = horizontal ? [Class("rtl:-scale-x-100")] : [] }),
        }.Render();
    }
}

/// <summary>Next-slide control, pinned to the trailing edge; disabled at the end unless the carousel loops.</summary>
public sealed class BzCarouselNext : Component
{
    public string AriaLabel { get; set; } = "Next slide";

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        var horizontal = ctx.IsHorizontal;
        return new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Icon,
            Disabled = new Prop<bool>(() => !ctx.CanScrollNext.Value),
            OnClick = ctx.ScrollNext,
            Attributes =
            [
                Class(horizontal
                    ? "bz-carousel-next absolute z-10 size-8 top-1/2 -end-12 -translate-y-1/2"
                    : "bz-carousel-next absolute z-10 size-8 start-1/2 -bottom-12 -translate-x-1/2 rotate-90"),
                Attr("aria-label", AriaLabel),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.ArrowRight, Attributes = horizontal ? [Class("rtl:-scale-x-100")] : [] }),
        }.Render();
    }
}

/// <summary>
/// One position dot per slide, the current one filled: buttons in a labelled group, each "Go to
/// slide N", the current one with <c>aria-current</c>. Renders nothing until the engine reports slides.
/// </summary>
public sealed class BzCarouselDots : Component
{
    public string AriaLabel { get; set; } = "Choose slide";

    /// <summary>Each dot's name, given its slide (from 1). Defaults to "Go to slide N".</summary>
    public Func<int, string>? DotAriaLabel { get; set; }

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        var label = AriaLabel;
        var dotLabel = DotAriaLabel;
        var attributes = Attributes;
        return Contents.Of([], new Slot(() => When(
            () => ctx.SlideCount.Value > 0,
            () => Div(
                Attr("data-slot", "carousel-dots"),
                Attr("role", "group"),
                Attr("aria-label", label),
                Class("bz-carousel-dots absolute inset-x-0 -bottom-8 flex items-center justify-center gap-2"),
                Splat(attributes),
                Each(
                    () =>
                    {
                        var indexes = new int[ctx.SlideCount.Value];
                        for (var i = 0; i < indexes.Length; i++)
                        {
                            indexes[i] = i;
                        }

                        return indexes;
                    },
                    i => i,
                    i => Button(
                        Attr("type", "button"),
                        Attr("aria-label", dotLabel?.Invoke(i + 1) is { Length: > 0 } name ? name : $"Go to slide {i + 1}"),
                        Attr("aria-current", () => ctx.CurrentIndex == i ? "true" : null),
                        Class(() => ctx.CurrentIndex == i ? ActiveDot : InactiveDot),
                        OnClick(() => ctx.ScrollTo(i))))))));
    }

    private const string ActiveDot =
        "bz-carousel-dot size-2 rounded-full border border-transparent transition-colors focus-visible:ring-ring/50 focus-visible:border-ring focus-visible:outline-hidden focus-visible:ring-2 bg-primary";

    private const string InactiveDot =
        "bz-carousel-dot size-2 rounded-full border border-transparent transition-colors focus-visible:ring-ring/50 focus-visible:border-ring focus-visible:outline-hidden focus-visible:ring-2 bg-primary/30 hover:bg-primary/50";
}

/// <summary>
/// Stops and restarts an autoplay carousel. Place it first inside the carousel, so it is the first
/// tab stop (WCAG 2.2.2). Renders nothing without <c>AutoplayInterval</c>.
/// </summary>
public sealed class BzCarouselPlayPause : Component
{
    public string PauseLabel { get; set; } = "Stop automatic slide rotation";

    public string PlayLabel { get; set; } = "Start automatic slide rotation";

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        if (ctx.AutoplayInterval <= 0)
        {
            return Contents.Of([], null);
        }

        var (pause, play) = (PauseLabel, PlayLabel);
        return new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Icon,
            OnClick = () =>
            {
                if (ctx.IsPlaying.Peek())
                {
                    ctx.Pause();
                }
                else
                {
                    ctx.Resume();
                }
            },
            Attributes =
            [
                Class("bz-carousel-play-pause absolute z-10 size-8 top-2 end-2"),
                Attr("aria-label", () => ctx.IsPlaying.Value ? pause : play),
                Splat(Attributes),
            ],
            ChildContent = new Slot(() => When(
                () => ctx.IsPlaying.Value,
                () => new BzIcon { Icon = BzGlyphs.PlayerPause }.Render(),
                () => new BzIcon { Icon = BzGlyphs.PlayerPlay }.Render())),
        }.Render();
    }
}
