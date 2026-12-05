using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum SkeletonAnimation { Shimmer, Pulse, None }

/// <summary>An animated placeholder block. Shape it with classes (<c>h-4 w-48</c>, <c>size-10 rounded-full</c>).</summary>
public sealed class BzSkeleton : Component
{
    public SkeletonAnimation Animation { get; set; } = SkeletonAnimation.Shimmer;

    public Slot? ChildContent { get; set; }

    internal static string AnimationClasses(SkeletonAnimation animation) => animation switch
    {
        SkeletonAnimation.Shimmer => "shimmer-block dark:[--bz-shimmer-highlight:color-mix(in_srgb,currentColor_8%,transparent)]",
        SkeletonAnimation.Pulse => "motion-safe:animate-pulse",
        _ => "",
    };

    protected override Node Build() =>
        SimplePart.Render("div", "skeleton", Tw.Merge("bz-skeleton", AnimationClasses(Animation)), Attributes, ChildContent, null,
            Attr("data-animation", BzButton.Kebab(Animation)));
}
