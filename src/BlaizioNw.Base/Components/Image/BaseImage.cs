using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

// Left out from upstream: the after-render probe of ts/image.ts (a cached image could load before
// Blazor attached @onload). Here the load/error listeners are on the element from the op that
// creates it, before the browser can fetch, so no load is lost. Static rendering is not a mode here.

/// <summary>Where an image is in its life.</summary>
public enum ImageStatus
{
    Idle,
    Loading,
    Loaded,
    Error,
}

public enum ImageLoading
{
    Eager,
    Lazy,
}

public enum ImageFetchPriority
{
    Auto,
    High,
    Low,
}

/// <summary>One responsive candidate registered by <see cref="BaseImageSource"/>.</summary>
public sealed record ImageSourceCandidate(string? SrcSet, string? Sizes, string? Media, string? Type);

/// <summary>
/// The state an image root shares with its parts, and with content inside them (a retry button in
/// the fallback): read it with <see cref="BaseImage.Current"/> while building.
/// </summary>
public sealed class ImageContext
{
    private readonly Action<ImageStatus>? _onChange;

    internal ImageContext(Action<ImageStatus>? onChange) => _onChange = onChange;

    /// <summary>The load status (tracked).</summary>
    public IReadOnlySignal<ImageStatus> Status => StatusSignal;

    internal Signal<ImageStatus> StatusSignal { get; } = new(ImageStatus.Loading);

    /// <summary>Bumped by <see cref="Retry"/>: the image element is made anew, so the browser fetches again.</summary>
    internal Signal<int> Attempt { get; } = new(0);

    internal Signal<IReadOnlyList<ImageSourceCandidate>> Sources { get; } = new(Array.Empty<ImageSourceCandidate>());

    internal string StateAttr => StatusSignal.Value switch
    {
        ImageStatus.Idle => "idle",
        ImageStatus.Loading => "loading",
        ImageStatus.Loaded => "loaded",
        _ => "error",
    };

    internal void Report(ImageStatus status)
    {
        if (StatusSignal.Peek() == status)
        {
            return;
        }

        StatusSignal.Value = status;
        _onChange?.Invoke(status);
    }

    /// <summary>Tries a failed image again. Does nothing unless it failed.</summary>
    public void Retry()
    {
        if (StatusSignal.Peek() != ImageStatus.Error)
        {
            return;
        }

        Attempt.Value++;
        Report(ImageStatus.Loading);
    }
}

/// <summary>
/// Image root: tracks the image's load status (idle, loading, loaded, error), shows a placeholder
/// while it loads and a fallback when it fails, can retry, and turns the image into a
/// <c>&lt;picture&gt;</c> when <see cref="BaseImageSource"/> candidates are given. The root
/// carries <c>data-state</c> so styles can fade the image in.
/// </summary>
public sealed class BaseImage : Component
{
    internal static readonly Context<ImageContext?> Context = new("BlaizioNw.Image", null);

    /// <summary>The root's element; <c>div</c> unless set (<c>figure</c>, <c>span</c>).</summary>
    public string Element { get; set; } = "div";

    /// <summary>Called when the status changes.</summary>
    public Action<ImageStatus>? OnStatusChange { get; set; }

    public Slot? ChildContent { get; set; }

    private ImageContext? _ctx;

    /// <summary>Tries a failed image again.</summary>
    public void Retry() => _ctx?.Retry();

    /// <summary>The image context provided above, or <see langword="null"/>. Call while building.</summary>
    public static ImageContext? Current => Use(Context);

    protected override Node Build()
    {
        var ctx = _ctx = new ImageContext(OnStatusChange);
        Provide(Context, ctx);
        return El(Element,
            Attr("data-slot", "image"),
            Attr("data-state", () => ctx.StateAttr),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The <c>&lt;img&gt;</c>. In the document once <see cref="Src"/> is set, revealed by the styles
/// through <c>data-state</c> (not <c>display</c>, which would break fade-ins). Inside a
/// <c>&lt;picture&gt;</c> when candidates are registered.
/// </summary>
public sealed class BaseImageImg : Component
{
    public Prop<string?> Src { get; set; }

    public string? Alt { get; set; }

    public string? SrcSet { get; set; }

    public string? Sizes { get; set; }

    public ImageLoading Loading { get; set; } = ImageLoading.Eager;

    public ImageFetchPriority FetchPriority { get; set; } = ImageFetchPriority.Auto;

    protected override Node Build()
    {
        var ctx = BaseImage.Current ?? new ImageContext(null);
        var src = Src;
        var (alt, srcSet, sizes, attrs) = (Alt, SrcSet, Sizes, Attributes);
        var loading = Loading == ImageLoading.Lazy ? "lazy" : null;
        var priority = FetchPriority switch
        {
            ImageFetchPriority.High => "high",
            ImageFetchPriority.Low => "low",
            _ => null,
        };

        // Every new source reports, the first one too: a source that is empty from the start is idle.
        string? reported = null;
        var first = true;
        new Effect(() =>
        {
            var value = src.Value;
            if (!first && value == reported)
            {
                return;
            }

            first = false;
            reported = value;
            ctx.Report(string.IsNullOrEmpty(value) ? ImageStatus.Idle : ImageStatus.Loading);
        });

        Node Img() => Html.Img(
            Attr("src", () => src.Value),
            alt is null ? Spread() : Attr("alt", alt),
            srcSet is null ? Spread() : Attr("srcset", srcSet),
            sizes is null ? Spread() : Attr("sizes", sizes),
            loading is null ? Spread() : Attr("loading", loading),
            priority is null ? Spread() : Attr("fetchpriority", priority),
            Attr("decoding", "async"),
            Attr("data-slot", "image-img"),
            Attr("data-state", () => ctx.StateAttr),
            On("load", _ => ctx.Report(ImageStatus.Loaded)),
            On("error", _ => ctx.Report(ImageStatus.Error)),
            Splat(attrs));

        // Keyed by the attempt: a retry makes a new element, and the browser a new request.
        Node Keyed() => Contents.Of([], new Slot(() => Each(() => new[] { ctx.Attempt.Value }, a => a, _ => Img())));

        return Contents.Of([], new Slot(() => When(
            () => !string.IsNullOrEmpty(src.Value),
            () => Contents.Of([], new Slot(() => When(
                () => ctx.Sources.Value.Count > 0,
                () => El("picture",
                    Attr("data-slot", "image-picture"),
                    Each(() => ctx.Sources.Value, s => s, s => El("source",
                        s.SrcSet is null ? Spread() : Attr("srcset", s.SrcSet),
                        s.Sizes is null ? Spread() : Attr("sizes", s.Sizes),
                        s.Media is null ? Spread() : Attr("media", s.Media),
                        s.Type is null ? Spread() : Attr("type", s.Type))),
                    Keyed()),
                Keyed))))));
    }
}

/// <summary>Shown only when the image failed. Offer a retry with <see cref="ImageContext.Retry"/>.</summary>
public sealed class BaseImageFallback : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = BaseImage.Current;
        var (attrs, child) = (Attributes, ChildContent);
        return Contents.Of([], new Slot(() => When(
            () => ctx?.Status.Value == ImageStatus.Error,
            () => Div(Attr("data-slot", "image-fallback"), Splat(attrs), child is null ? Spread() : child))));
    }
}

/// <summary>Shown while the image has not settled (idle or loading): a skeleton, a colour wash.</summary>
public sealed class BaseImagePlaceholder : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var ctx = BaseImage.Current;
        var (attrs, child) = (Attributes, ChildContent);
        return Contents.Of([], new Slot(() => When(
            () => ctx is null || ctx.Status.Value is ImageStatus.Idle or ImageStatus.Loading,
            () => Div(Attr("data-slot", "image-placeholder"), Splat(attrs), child is null ? Spread() : child))));
    }
}

/// <summary>
/// One responsive or art-direction candidate. Renders nothing: the image renders every registered
/// candidate as a <c>&lt;source&gt;</c> before the <c>&lt;img&gt;</c> inside a <c>&lt;picture&gt;</c>.
/// </summary>
public sealed class BaseImageSource : Component
{
    public string? SrcSet { get; set; }

    public string? Sizes { get; set; }

    public string? Media { get; set; }

    public string? Type { get; set; }

    protected override Node Build()
    {
        var ctx = BaseImage.Current;
        var candidate = new ImageSourceCandidate(SrcSet, Sizes, Media, Type);
        if (ctx is not null)
        {
            ctx.Sources.Value = ctx.Sources.Peek().Concat(new[] { candidate }).ToArray();
            OnCleanup(() => ctx.Sources.Value = ctx.Sources.Peek().Where(c => !ReferenceEquals(c, candidate)).ToArray());
        }

        return Contents.Of([], null);
    }
}
