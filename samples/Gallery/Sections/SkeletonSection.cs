using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class SkeletonSection
{
    public const string Title = "Skeleton";

    public static Node Build() =>
        Div(Class("row"),
            new BzSkeleton { Attributes = [Style("width:3rem;height:3rem;border-radius:9999px")] },
            Div(Style("display:grid;gap:.5rem"),
                new BzSkeleton { Attributes = [Style("width:15rem;height:1rem")] },
                new BzSkeleton { Animation = SkeletonAnimation.Pulse, Attributes = [Style("width:12rem;height:1rem")] },
                new BzSkeleton { Animation = SkeletonAnimation.None, Attributes = [Style("width:9rem;height:1rem")] }));
}
