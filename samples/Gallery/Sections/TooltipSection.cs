using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class TooltipSection
{
    public const string Title = "Tooltip";

    public static Node Build() => Div(Class("row"),
        new BzTooltipProvider
        {
            ChildContent = new Slot(() => new Content[]
            {
                Tip("tooltip-top", "Top", Side.Top, TooltipVariant.Default, arrow: false),
                Tip("tooltip-right", "Right", Side.Right, TooltipVariant.Primary, arrow: true),
                Tip("tooltip-bottom", "Bottom", Side.Bottom, TooltipVariant.Success, arrow: true),
                Tip("tooltip-left", "Left", Side.Left, TooltipVariant.Destructive, arrow: false),
            }),
        },
        new BzTooltip
        {
            Disabled = true,
            ChildContent = new Slot(() => new Content[]
            {
                new BzTooltipTrigger
                {
                    RenderAs = new Slot<BzRenderProps>(p => new BzButton { Variant = ButtonVariant.Ghost, Attributes = [Id("tooltip-disabled"), Splat(p.Attributes)], ChildContent = new Slot(() => "Disabled tooltip") }),
                },
                new BzTooltipContent { ChildContent = new Slot(() => "Never shown") },
            }),
        });

    private static Node Tip(string id, string side, Side placement, TooltipVariant variant, bool arrow) => new BzTooltip
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzTooltipTrigger
            {
                RenderAs = new Slot<BzRenderProps>(p => new BzButton { Variant = ButtonVariant.Outline, Attributes = [Id(id), Splat(p.Attributes)], ChildContent = new Slot(() => side) }),
            },
            new BzTooltipContent
            {
                Side = placement,
                Variant = variant,
                Attributes = [Attr("data-tip", id)],
                ChildContent = new Slot(() => new Content[]
                {
                    "Add to library",
                    arrow ? new BzTooltipArrow() : Spread(),
                }),
            },
        }),
    }.Render();
}
