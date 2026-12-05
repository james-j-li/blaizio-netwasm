using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

// Left out from upstream: the inline onload script for statically rendered pages (there is no
// static render here; the image's own load event always reaches C#).

/// <summary>
/// Avatar root: tracks its image's load status so the fallback shows until (or unless) the image
/// loads, from the browser's own load/error events.
/// </summary>
public sealed class BaseAvatar : Component
{
    internal static readonly Context<Signal<ImageStatus>?> Context = new("BlaizioNw.Avatar", null);

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        Provide(Context, new Signal<ImageStatus>(ImageStatus.Loading));
        return Span(Attr("data-slot", "avatar"), Splat(Attributes), ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>Shown while the avatar's image has not loaded (loading or failed): initials, an icon.</summary>
public sealed class BaseAvatarFallback : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var status = Use(BaseAvatar.Context);
        var attrs = Attributes;
        var child = ChildContent;
        return Contents.Of([], new Slot(() => When(
            () => status?.Value != ImageStatus.Loaded,
            () => Span(Attr("data-slot", "avatar-fallback"), Splat(attrs), child is null ? Spread() : child))));
    }
}

/// <summary>
/// The avatar's image: always in the document so it can load, hidden (<c>display:none</c>) until
/// it has. A source that is taken away counts as failed, so the fallback comes back.
/// </summary>
public sealed class BaseAvatarImage : Component
{
    public Prop<string?> Src { get; set; }

    public string? Alt { get; set; }

    protected override Node Build()
    {
        var status = Use(BaseAvatar.Context) ?? new Signal<ImageStatus>(ImageStatus.Loading);
        var src = Src;
        var first = true;
        string? last = null;
        new Effect(() =>
        {
            var value = src.Value;
            if (first)
            {
                first = false;
                last = value;
                return;
            }

            if (value == last)
            {
                return;
            }

            last = value;
            status.Value = string.IsNullOrEmpty(value) ? ImageStatus.Error : ImageStatus.Loading;
        });
        return Img(
            Attr("src", () => src.Value),
            Alt is null ? Spread() : Attr("alt", Alt),
            Attr("data-slot", "avatar-image"),
            Style(() => status.Value == ImageStatus.Loaded ? null : "display:none"),
            On("load", _ => status.Value = ImageStatus.Loaded),
            On("error", _ => status.Value = ImageStatus.Error),
            Splat(Attributes));
    }
}
