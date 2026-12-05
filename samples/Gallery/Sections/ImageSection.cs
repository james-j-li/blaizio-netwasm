using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ImageSection
{
    public const string Title = "Image";

    public static Node Build()
    {
        BzImage? failing = null;
        failing = new BzImage
        {
            Src = AvatarSection.Broken,
            Alt = "A picture that fails",
            Ratio = 4 / 3.0,
            Attributes = [Id("image-broken"), Style("width:12rem")],
            ChildContent = new Slot(() => new BzImageFallback
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.Photo },
                    Span("Could not load"),
                    new BzButton { Size = ButtonSize.Xs, Variant = ButtonVariant.Outline, Attributes = [Id("image-retry")], OnClick = () => failing!.Retry(), ChildContent = new Slot(() => "Retry") },
                }),
            }),
        };
        return Div(Class("row"), Style("align-items:flex-start"),
            new BzImage
            {
                Src = AvatarSection.Picture,
                Alt = "A drawn person",
                Ratio = 1,
                Caption = new Slot(() => "A figure with a caption"),
                Attributes = [Id("image-ok"), Style("width:12rem")],
                ChildContent = new Slot(() => new BzImagePlaceholder { ChildContent = new Slot(() => new BzSkeleton { Attributes = [Style("position:absolute;inset:0")] }) }),
            },
            failing);
    }
}
