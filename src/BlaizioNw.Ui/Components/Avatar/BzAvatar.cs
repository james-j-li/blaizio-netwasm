using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum AvatarSize { Default, Sm, Lg }

public enum AvatarBadgePosition { BottomEnd, TopEnd, TopStart, BottomStart }

/// <summary>
/// Styled avatar root. Compose with <see cref="BzAvatarImage"/> and <see cref="BzAvatarFallback"/>;
/// <see cref="Size"/> reaches the style sheet as <c>data-size</c>.
/// </summary>
public sealed class BzAvatar : Component
{
    public AvatarSize Size { get; set; } = AvatarSize.Default;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-avatar group/avatar relative flex shrink-0 select-none after:absolute after:inset-0 " +
        "after:border after:border-border after:mix-blend-darken dark:after:mix-blend-lighten";

    protected override Node Build() => new BaseAvatar
    {
        ChildContent = ChildContent,
        Attributes = [Attr("data-size", BzButton.Kebab(Size)), Class(BaseClasses), Splat(Attributes)],
    }.Render();
}

/// <summary>The avatar's image, shown once it loads.</summary>
public sealed class BzAvatarImage : Component
{
    public Prop<string?> Src { get; set; }

    public string? Alt { get; set; }

    protected override Node Build() => new BaseAvatarImage
    {
        Src = Src,
        Alt = Alt,
        Attributes = [Class("bz-avatar-image aspect-square size-full object-cover"), Splat(Attributes)],
    }.Render();
}

/// <summary>Initials or an icon, shown until (or unless) the image loads.</summary>
public sealed class BzAvatarFallback : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() => new BaseAvatarFallback
    {
        ChildContent = ChildContent,
        Attributes = [Class("bz-avatar-fallback flex size-full items-center justify-center text-sm group-data-[size=sm]/avatar:text-xs"), Splat(Attributes)],
    }.Render();
}

/// <summary>
/// A status dot pinned to a corner of the avatar. It follows the avatar's size unless
/// <see cref="AutoSize"/> is off: turn it off when it carries content (a count) and size it yourself.
/// </summary>
public sealed class BzAvatarBadge : Component
{
    public AvatarBadgePosition Position { get; set; } = AvatarBadgePosition.BottomEnd;

    public bool AutoSize { get; set; } = true;

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-avatar-badge absolute z-10 inline-flex items-center justify-center " +
        "rounded-full bg-blend-color ring-2 select-none";

    internal const string AutoSizeClasses =
        "group-data-[size=sm]/avatar:size-2 group-data-[size=sm]/avatar:[&>svg]:hidden " +
        "group-data-[size=default]/avatar:size-2.5 group-data-[size=default]/avatar:[&>svg]:size-2 " +
        "group-data-[size=lg]/avatar:size-3 group-data-[size=lg]/avatar:[&>svg]:size-2";

    internal static string PositionClasses(AvatarBadgePosition position) => position switch
    {
        AvatarBadgePosition.TopEnd => "top-0 end-0",
        AvatarBadgePosition.TopStart => "top-0 start-0",
        AvatarBadgePosition.BottomStart => "bottom-0 start-0",
        _ => "bottom-0 end-0",
    };

    protected override Node Build() =>
        SimplePart.Render("span", "avatar-badge", Tw.Merge(BaseClasses, PositionClasses(Position), AutoSize ? AutoSizeClasses : null), Attributes, ChildContent);
}

/// <summary>An overlapping row of avatars, optionally ending in a <see cref="BzAvatarGroupCount"/>.</summary>
public sealed class BzAvatarGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "avatar-group",
            "bz-avatar-group group/avatar-group flex -space-x-2 " +
            "*:data-[slot=avatar]:ring-2 *:data-[slot=avatar]:ring-background",
            Attributes, ChildContent);
}

/// <summary>The "+3" bubble at the end of an avatar group.</summary>
public sealed class BzAvatarGroupCount : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "avatar-group-count",
            "bz-avatar-group-count relative flex shrink-0 items-center justify-center ring-2 ring-background",
            Attributes, ChildContent);
}
