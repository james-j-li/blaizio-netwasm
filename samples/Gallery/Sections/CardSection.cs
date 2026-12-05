using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class CardSection
{
    public const string Title = "Card";

    public static Node Build() =>
        Div(Class("row"), Style("align-items:flex-start"),
            new BzCard
            {
                Attributes = [Style("width:22rem")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCardHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCardTitle { ChildContent = new Slot(() => "Login to your account") },
                            new BzCardDescription { ChildContent = new Slot(() => "Enter your email below to login.") },
                            new BzCardAction { ChildContent = new Slot(() => new BzButton { Variant = ButtonVariant.Link, ChildContent = new Slot(() => "Sign up") }) },
                        }),
                    },
                    new BzCardContent { ChildContent = new Slot(() => P(Style("margin:0"), "The card's body: forms, lists, anything.")) },
                    new BzCardFooter { ChildContent = new Slot(() => new BzButton { Attributes = [Style("width:100%")], ChildContent = new Slot(() => "Login") }) },
                }),
            },
            new BzCard
            {
                Size = CardSize.Sm,
                Attributes = [Style("width:16rem")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCardHeader { ChildContent = new Slot(() => new BzCardTitle { ChildContent = new Slot(() => "Small card") }) },
                    new BzCardContent { ChildContent = new Slot(() => "Tighter spacing.") },
                }),
            });
}
