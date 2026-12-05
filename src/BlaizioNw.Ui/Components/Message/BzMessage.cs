using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum MessageAlign { Start, End }

/// <summary>
/// One turn of a conversation: an optional avatar beside a column of header, bubbles and footer.
/// <see cref="Align"/> picks the sender's side; bubbles inside follow it.
/// </summary>
public sealed class BzMessage : Component
{
    public MessageAlign Align { get; set; } = MessageAlign.Start;

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message", "bz-message group/message relative flex w-full min-w-0 gap-2 text-sm data-[align=end]:flex-row-reverse",
            Attributes, ChildContent, null, Attr("data-align", BzButton.Kebab(Align)));
}

/// <summary>The avatar slot, anchored to the message's bottom edge.</summary>
public sealed class BzMessageAvatar : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message-avatar",
            "bz-message-avatar flex w-fit min-w-8 shrink-0 items-center justify-center self-end overflow-hidden " +
            "group-has-data-[slot=message-footer]/message:-translate-y-8",
            Attributes, ChildContent);
}

/// <summary>The content column: header, bubbles, footer.</summary>
public sealed class BzMessageContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message-content",
            "bz-message-content flex w-full min-w-0 flex-col gap-2.5 break-words " +
            "group-data-[align=end]/message:*:data-slot:self-end",
            Attributes, ChildContent);
}

/// <summary>A band above the bubbles: sender, time, badges.</summary>
public sealed class BzMessageHeader : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message-header",
            "bz-message-header flex max-w-full min-w-0 items-center gap-2 px-3 " +
            "group-has-data-[variant=ghost]/message:px-0",
            Attributes, ChildContent);
}

/// <summary>A band below the bubbles: delivery state, quick actions.</summary>
public sealed class BzMessageFooter : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message-footer",
            "bz-message-footer flex max-w-full min-w-0 items-center gap-2 px-3 " +
            "group-has-data-[variant=ghost]/message:px-0 group-data-[align=end]/message:justify-end",
            Attributes, ChildContent);
}

/// <summary>Consecutive messages from one sender, stacked.</summary>
public sealed class BzMessageGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "message-group", "bz-message-group flex min-w-0 flex-col gap-2", Attributes, ChildContent);
}
