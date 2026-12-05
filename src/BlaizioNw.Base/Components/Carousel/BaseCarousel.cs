// Port of Blaizio.Base/Components/Carousel (BaseCarousel, BaseCarouselContent, BaseCarouselItem,
// CarouselSlidePosition). The cascaded root and its StateChanged event become a CarouselContext of
// signals; the after-render reconciler (scroll to a new controlled SelectedIndex) is an effect.
// Left out: the debug warning for an unnamed region, prerender diagnostics.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>What a carousel's <c>SlideAriaLabel</c> receives: a slide's place among the slides.</summary>
public sealed class CarouselSlidePosition
{
    internal CarouselSlidePosition(int position, int count)
    {
        Position = position;
        Count = count;
    }

    /// <summary>The slide's place, counting from 1.</summary>
    public int Position { get; }

    /// <summary>How many slides the carousel has.</summary>
    public int Count { get; }
}

/// <summary>
/// What a <see cref="BaseCarousel"/> shares with its viewport, slides and controls: the selected
/// slide, the edge flags and slide count the scroll engine (ts/carousel.ts) reports, and the moves.
/// </summary>
public sealed class CarouselContext
{
    internal static readonly Context<CarouselContext> Context = new("BlaizioNw.Carousel");

    private readonly IBzScripts _scripts;
    private readonly Signal<IReadOnlyList<object>> _slides = new(Array.Empty<object>());
    private IBzScriptHandle? _engine;
    private int _engineIndex;
    private bool _pendingScroll;
    private int _pendingTarget;

    internal CarouselContext(
        Controllable<int> index,
        Orientation orientation,
        bool loop,
        int autoplayInterval,
        string slideRoleDescription,
        Func<CarouselSlidePosition, string>? slideAriaLabel,
        Action<bool>? onPlayingChange,
        IBzScripts scripts)
    {
        Index = index;
        Orientation = orientation;
        Loop = loop;
        AutoplayInterval = autoplayInterval;
        SlideRoleDescription = slideRoleDescription;
        SlideAriaLabel = slideAriaLabel;
        OnPlayingChange = onPlayingChange;
        _scripts = scripts;
    }

    /// <summary>The selected slide (zero-based).</summary>
    public Controllable<int> Index { get; }

    /// <summary>The selected slide (tracked).</summary>
    public int CurrentIndex => Index.Value;

    public Orientation Orientation { get; }

    public bool IsHorizontal => Orientation == Orientation.Horizontal;

    public bool Loop { get; }

    public int AutoplayInterval { get; }

    public string SlideRoleDescription { get; }

    private Func<CarouselSlidePosition, string>? SlideAriaLabel { get; }

    private Action<bool>? OnPlayingChange { get; }

    /// <summary>The number of slides, as the scroll engine last reported it.</summary>
    public Signal<int> SlideCount { get; } = new(0);

    public Signal<bool> CanScrollPrev { get; } = new(false);

    public Signal<bool> CanScrollNext { get; } = new(false);

    /// <summary>Autoplay rotation is running.</summary>
    public Signal<bool> IsPlaying { get; } = new(false);

    /// <summary>The root element (the arrow keys are listened for there).</summary>
    internal Element? Root { get; set; }

    /// <summary>The carousel this part is inside. Throws outside a <see cref="BaseCarousel"/>.</summary>
    public static CarouselContext Current => Use(Context);

    public void ScrollPrev() => _engine?.Invoke("scrollPrev");

    public void ScrollNext() => _engine?.Invoke("scrollNext");

    public void ScrollTo(int index) => _engine?.Invoke("scrollTo", new BzArgs().Number(index));

    /// <summary>Stops autoplay rotation until <see cref="Resume"/>.</summary>
    public void Pause() => _engine?.Invoke("pause");

    /// <summary>Starts (or restarts) autoplay rotation; works under prefers-reduced-motion too.</summary>
    public void Resume() => _engine?.Invoke("play");

    internal void RegisterSlide(object slide)
    {
        var next = new List<object>(_slides.Peek()) { slide };
        _slides.Value = next;
    }

    internal void UnregisterSlide(object slide)
    {
        var next = new List<object>(_slides.Peek());
        next.Remove(slide);
        _slides.Value = next;
    }

    /// <summary>The default name of a slide: <c>SlideAriaLabel</c>'s words, else "N of M" (tracked).</summary>
    internal string? SlideName(object slide)
    {
        var slides = _slides.Value;
        var position = IndexOf(slides, slide) + 1;
        var count = slides.Count;
        if (position == 0 || count == 0)
        {
            return null;
        }

        return SlideAriaLabel?.Invoke(new CarouselSlidePosition(position, count)) is { Length: > 0 } name ? name : $"{position} of {count}";
    }

    private static int IndexOf(IReadOnlyList<object> list, object item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    internal void AttachViewport(Element viewport)
    {
        if (_engine is not null)
        {
            return;
        }

        var args = new BzArgs()
            .Element(viewport)
            .Ref(new BzCallbacks(OnScriptCall))
            .Object(o => o
                .Name("horizontal").Bool(IsHorizontal)
                .Name("loop").Bool(Loop)
                .Name("autoplayMs").Number(AutoplayInterval));
        if (Root is not null)
        {
            args.Element(Root);
        }

        _engine = _scripts.Create("carousel", "createCarousel", args);
    }

    internal void DetachViewport()
    {
        _engine?.Dispose();
        _engine = null;
    }

    private void OnScriptCall(string method, BzJsonValue args)
    {
        if (method == "OnPlayingChanged")
        {
            var playing = args[0].AsBool();
            if (IsPlaying.Peek() != playing)
            {
                IsPlaying.Value = playing;
                OnPlayingChange?.Invoke(playing);
            }
        }
        else if (method == "OnScrollState")
        {
            OnScrollState(args[0].AsInt(), args[1].AsBool(), args[2].AsBool(), args[3].AsInt(), args[4].AsBool());
        }
    }

    private void OnScrollState(int index, bool canPrev, bool canNext, int count, bool settled)
    {
        var moved = index != _engineIndex;
        _engineIndex = index;
        CanScrollPrev.Value = canPrev;
        CanScrollNext.Value = canNext;

        // While the viewport scrolls toward the bound index (the initial default, a new controlled
        // value), the positions passed on the way are not selections: swallow them until it arrives.
        if (_pendingScroll)
        {
            if (index == Index.Signal.Peek())
            {
                _pendingScroll = false;
            }
            else if (settled)
            {
                // It came to rest elsewhere (a drag, the wheel, a resize interrupted it).
                _pendingScroll = false;
                Index.Set(index);
            }
        }
        else if (moved && index != Index.Signal.Peek())
        {
            Index.Set(index);
        }

        SlideCount.Value = count;
    }

    // Scrolls the viewport to the bound index whenever it differs from where the engine is.
    internal void Reconcile(int target, int count)
    {
        if (_engine is null || target == _engineIndex || target < 0 || target >= count)
        {
            return;
        }

        if (_pendingScroll && target == _pendingTarget)
        {
            return;
        }

        _pendingScroll = true;
        _pendingTarget = target;
        ScrollTo(target);
    }
}

/// <summary>
/// Headless carousel root: a named region that shares its state with the viewport
/// (<see cref="BaseCarouselContent"/>), the slides (<see cref="BaseCarouselItem"/>) and the controls.
/// The scrolling itself is a CSS scroll-snap viewport driven by ts/carousel.ts.
/// </summary>
public sealed class BaseCarousel : Component
{
    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>Wrap around at the ends.</summary>
    public bool Loop { get; set; }

    /// <summary>
    /// Advance every N milliseconds (0 = off). Never auto-starts under prefers-reduced-motion; hover
    /// suspends it, keyboard focus or a drag stops it until <see cref="CarouselContext.Resume"/>.
    /// </summary>
    public int AutoplayInterval { get; set; }

    /// <summary>Called when rotation starts or stops.</summary>
    public Action<bool>? OnPlayingChange { get; set; }

    /// <summary>Controlled selected slide (zero-based); the carousel scrolls to a new value.</summary>
    public Signal<int>? SelectedIndex { get; set; }

    public int DefaultSelectedIndex { get; set; }

    public Action<int>? OnSelectedIndexChange { get; set; }

    /// <summary>The region's accessible name. A carousel region must be named.</summary>
    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    public string RoleDescription { get; set; } = "carousel";

    public string SlideRoleDescription { get; set; } = "slide";

    /// <summary>Each slide's name, given its place among the slides. Defaults to "N of M".</summary>
    public Func<CarouselSlidePosition, string>? SlideAriaLabel { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = new CarouselContext(
            new Controllable<int>(SelectedIndex, DefaultSelectedIndex, OnSelectedIndexChange),
            Orientation,
            Loop,
            AutoplayInterval,
            SlideRoleDescription,
            SlideAriaLabel,
            OnPlayingChange,
            BzScripts.Current);
        Provide(CarouselContext.Context, ctx);
        _ = new Effect(() => ctx.Reconcile(ctx.Index.Value, ctx.SlideCount.Value));
        var root = Div(
            Attr("data-slot", "carousel"),
            Attr("role", "region"),
            Attr("aria-roledescription", RoleDescription),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            Attr("data-orientation", Orientation.ToAttribute()),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        ctx.Root = root;
        return root;
    }
}

/// <summary>
/// The scroll viewport: a flex + scroll-snap container whose children are the slides, out of the
/// tab order (only the controls are tab stops). ts/carousel.ts attaches here.
/// </summary>
public sealed class BaseCarouselContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        var viewport = Div(
            Attr("data-slot", "carousel-content"),
            Attr("tabindex", "-1"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
        OnMount(() => ctx.AttachViewport(viewport));
        OnCleanup(ctx.DetachViewport);
        return viewport;
    }
}

/// <summary>A slide: <c>role="group"</c>, announced as a slide and named "N of M" unless it has its own name.</summary>
public sealed class BaseCarouselItem : Component
{
    /// <summary>Replaces the default "N of M" name.</summary>
    public string? AriaLabel { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = CarouselContext.Current;
        var token = new object();
        ctx.RegisterSlide(token);
        OnCleanup(() => ctx.UnregisterSlide(token));
        var label = AriaLabel;
        return Div(
            Attr("data-slot", "carousel-item"),
            Attr("role", "group"),
            Attr("aria-roledescription", ctx.SlideRoleDescription),
            Attr("aria-label", () => label ?? ctx.SlideName(token)),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}
