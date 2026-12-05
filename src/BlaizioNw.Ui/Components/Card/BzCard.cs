using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum CardSize { Default, Sm }

/// <summary>
/// A surface grouping content. Compose with the header, title, description, action, content and
/// footer parts; <see cref="Size"/> reaches the style sheet as <c>data-size</c>.
/// </summary>
public sealed class BzCard : Component
{
    public CardSize Size { get; set; } = CardSize.Default;

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card", "bz-card group/card flex flex-col", Attributes, ChildContent, null,
            Attr("data-size", BzButton.Kebab(Size)));
}

/// <summary>The card's header: a grid that grows a second column for a <see cref="BzCardAction"/>.</summary>
public sealed class BzCardHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-header",
            "bz-card-header group/card-header @container/card-header grid auto-rows-min items-start " +
            "has-data-[slot=card-action]:grid-cols-[1fr_auto] has-data-[slot=card-description]:grid-rows-[auto_auto]",
            Attributes, ChildContent);
}

/// <summary>The card's title, in the heading font (<c>--font-heading</c>).</summary>
public sealed class BzCardTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-title", "bz-card-title bz-font-heading", Attributes, ChildContent);
}

/// <summary>The card's subtitle.</summary>
public sealed class BzCardDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-description", "bz-card-description", Attributes, ChildContent);
}

/// <summary>A header action (a button), top-right of the header.</summary>
public sealed class BzCardAction : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-action", "bz-card-action col-start-2 row-span-2 row-start-1 self-start justify-self-end", Attributes, ChildContent);
}

/// <summary>The card's body.</summary>
public sealed class BzCardContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-content", "bz-card-content", Attributes, ChildContent);
}

/// <summary>The card's footer row.</summary>
public sealed class BzCardFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "card-footer", "bz-card-footer flex items-center", Attributes, ChildContent);
}
