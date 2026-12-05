using System;
using System.Globalization;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum ImageFit { Cover, Contain, Fill, None, ScaleDown }

/// <summary>
/// A content image over <see cref="BaseImage"/>: fades in when loaded, reserves its box with
/// <see cref="Ratio"/>, blurs up from <see cref="PlaceholderSrc"/>, and takes a
/// <see cref="BzImagePlaceholder"/>, <see cref="BzImageFallback"/> and <see cref="BzImageSource"/>
/// candidates in <see cref="ChildContent"/>. A <see cref="Caption"/> makes it a
/// <c>&lt;figure&gt;</c>. <see cref="Retry"/> requests a failed source again.
/// </summary>
public sealed class BzImage : Component
{
    public Prop<string?> Src { get; set; }

    public string? Alt { get; set; }

    public string? SrcSet { get; set; }

    public string? Sizes { get; set; }

    public ImageLoading Loading { get; set; } = ImageLoading.Eager;

    public ImageFetchPriority FetchPriority { get; set; } = ImageFetchPriority.Auto;

    /// <summary>A low-resolution stand-in (a data URI) painted blurred under the image until it loads.</summary>
    public string? PlaceholderSrc { get; set; }

    /// <summary>Width divided by height, reserved before the image arrives.</summary>
    public double? Ratio { get; set; }

    public ImageFit Fit { get; set; } = ImageFit.Cover;

    public Slot? Caption { get; set; }

    public Action<ImageStatus>? OnStatusChange { get; set; }

    public string? MediaClass { get; set; }

    public string? ImgClass { get; set; }

    public string? CaptionClass { get; set; }

    public Slot? ChildContent { get; set; }

    private BaseImage? _root;

    /// <summary>Requests a failed source again (wire it to a button in the fallback).</summary>
    public void Retry() => _root?.Retry();

    internal static string FitClass(ImageFit fit) => fit switch
    {
        ImageFit.Contain => "object-contain",
        ImageFit.Fill => "object-fill",
        ImageFit.None => "object-none",
        ImageFit.ScaleDown => "object-scale-down",
        _ => "object-cover",
    };

    protected override Node Build()
    {
        var fit = FitClass(Fit);
        var (src, alt, srcSet, sizes, loading, priority) = (Src, Alt, SrcSet, Sizes, Loading, FetchPriority);
        var (placeholder, ratio, caption, child) = (PlaceholderSrc, Ratio, Caption, ChildContent);
        var (mediaClass, imgClass, captionClass) = (MediaClass, ImgClass, CaptionClass);
        _root = new BaseImage
        {
            Element = caption is not null ? "figure" : "div",
            OnStatusChange = OnStatusChange,
            Attributes = [Class("bz-image group/image block"), Splat(Attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                Div(
                    Attr("data-slot", "image-media"),
                    Class(Tw.Merge("relative w-full overflow-hidden", mediaClass)),
                    ratio is { } r ? Style("aspect-ratio: " + r.ToString(CultureInfo.InvariantCulture)) : Spread(),
                    placeholder is null
                        ? Spread()
                        : Img(
                            Attr("src", placeholder),
                            Attr("alt", ""),
                            Attr("aria-hidden", "true"),
                            Attr("data-slot", "image-blur"),
                            Class(Tw.Merge("absolute inset-0 size-full scale-105 blur-lg transition-opacity duration-500 group-data-[state=loaded]/image:opacity-0", fit))),
                    new BaseImageImg
                    {
                        Src = src,
                        Alt = alt,
                        SrcSet = srcSet,
                        Sizes = sizes,
                        Loading = loading,
                        FetchPriority = priority,
                        Attributes = [Class(Tw.Merge("size-full opacity-0 transition-opacity duration-500 data-[state=loaded]:opacity-100", fit, imgClass))],
                    },
                    child is null ? Spread() : child),
                caption is null
                    ? Spread()
                    : El("figcaption", Attr("data-slot", "image-caption"), Class(Tw.Merge("mt-2 text-sm text-muted-foreground", captionClass)), caption),
            }),
        };
        return _root.Render();
    }
}

/// <summary>Covers the media box when the source fails. Pair with <see cref="BzImage.Retry"/>.</summary>
public sealed class BzImageFallback : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseImageFallback
    {
        ChildContent = ChildContent,
        Attributes = [Class("absolute inset-0 flex flex-col items-center justify-center gap-1.5 bg-muted text-sm text-muted-foreground"), Splat(Attributes)],
    }.Render();
}

/// <summary>Covers the media box until the image settles; put a <see cref="BzSkeleton"/> inside.</summary>
public sealed class BzImagePlaceholder : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseImagePlaceholder
    {
        ChildContent = ChildContent,
        Attributes = [Class("absolute inset-0 flex items-center justify-center bg-muted"), Splat(Attributes)],
    }.Render();
}

/// <summary>A responsive or art-direction candidate; the image becomes a <c>&lt;picture&gt;</c>.</summary>
public sealed class BzImageSource : Component
{
    public string? SrcSet { get; set; }

    public string? Sizes { get; set; }

    public string? Media { get; set; }

    public string? Type { get; set; }

    protected override Node Build() => new BaseImageSource { SrcSet = SrcSet, Sizes = Sizes, Media = Media, Type = Type }.Render();
}
