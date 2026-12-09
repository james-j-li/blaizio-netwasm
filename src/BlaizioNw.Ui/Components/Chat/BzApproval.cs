// New here (not in upstream Blaizio): a question an agent asks before it acts, drawn from an ApprovalPart.
using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Asks the person before the model acts ("Send the email?"): the title, an optional detail, and
/// Approve and Reject. Once answered (or cancelled, when the reply ends first) the card gives way to a
/// quiet line that says the outcome. <see cref="BzChat"/> draws one for every
/// <see cref="ApprovalPart"/> and answers through <see cref="ChatSession.Approve"/> and
/// <see cref="ChatSession.Reject"/>; on its own, handle <see cref="OnAnswer"/>.
/// </summary>
public sealed class BzApproval : Component
{
    /// <summary>The approval to show. Required.</summary>
    public ApprovalPart? Part { get; set; }

    /// <summary>Called with true for Approve and false for Reject. Without it, the buttons set the part's state.</summary>
    public Action<bool>? OnAnswer { get; set; }

    public string ApproveLabel { get; set; } = "Approve";

    public string RejectLabel { get; set; } = "Reject";

    /// <summary>The outcome lines' first words.</summary>
    public string ApprovedLabel { get; set; } = "Approved";

    public string RejectedLabel { get; set; } = "Rejected";

    public string CancelledLabel { get; set; } = "Not answered";

    internal const string BaseClasses =
        "bz-approval flex w-full min-w-0 flex-col gap-3 rounded-lg border bg-background p-3 text-sm";

    // Approve and Reject: 44px tall on touch screens, unchanged for a mouse.
    internal const string TouchClasses = "pointer-coarse:h-11 pointer-coarse:px-4";

    internal const string OutcomeClasses =
        "bz-approval-outcome flex min-w-0 items-center gap-1.5 text-xs text-muted-foreground";

    protected override Node Build()
    {
        var part = Part ?? throw new InvalidOperationException("BzApproval needs a Part.");
        var onAnswer = OnAnswer;
        var (approve, reject) = (ApproveLabel, RejectLabel);
        var (approved, rejected, cancelled) = (ApprovedLabel, RejectedLabel, CancelledLabel);

        void Answer(bool yes)
        {
            if (part.State.Peek() != ApprovalState.Waiting)
            {
                return;
            }

            if (onAnswer is not null)
            {
                onAnswer(yes);
            }
            else
            {
                part.State.Value = yes ? ApprovalState.Approved : ApprovalState.Rejected;
            }
        }

        Node Card() => Div(
            Attr("data-slot", "approval"),
            Attr("data-state", "waiting"),
            Attr("role", "group"),
            Attr("aria-label", part.Title),
            Primitive.Splat(Attributes, BaseClasses),
            Div(Class("flex min-w-0 items-start gap-2"),
                new BzIcon { Icon = BzGlyphs.Shield, Attributes = [Class("mt-0.5 size-4 shrink-0 text-muted-foreground"), Attr("aria-hidden", "true")] },
                Div(Class("flex min-w-0 flex-col gap-1"),
                    Div(Attr("data-slot", "approval-title"), Class("font-medium text-foreground"), part.Title),
                    part.Detail is { Length: > 0 } detail
                        ? Div(Attr("data-slot", "approval-detail"), Class("text-xs leading-relaxed whitespace-pre-wrap break-words text-muted-foreground"), detail)
                        : Spread())),
            Div(Attr("data-slot", "approval-actions"), Class("flex flex-wrap items-center gap-2 ps-6"),
                new BzButton
                {
                    Size = ButtonSize.Sm,
                    Attributes = [Attr("data-slot", "approval-approve"), Class(TouchClasses)],
                    OnClick = () => Answer(true),
                    ChildContent = new Slot(() => approve),
                },
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Attr("data-slot", "approval-reject"), Class(TouchClasses)],
                    OnClick = () => Answer(false),
                    ChildContent = new Slot(() => reject),
                }));

        Node Outcome(ApprovalState state) => Div(
            Attr("data-slot", "approval"),
            Attr("data-state", BzButton.Kebab(state)),
            Attr("role", "status"),
            Primitive.Splat(Attributes, OutcomeClasses),
            new BzIcon
            {
                Icon = state switch
                {
                    ApprovalState.Approved => BzGlyphs.CircleCheck,
                    ApprovalState.Rejected => BzGlyphs.CircleX,
                    _ => BzGlyphs.CircleDashed,
                },
                Attributes = [Class("size-3.5 shrink-0"), Attr("aria-hidden", "true")],
            },
            Span(Class("shrink-0 font-medium text-foreground"), state switch
            {
                ApprovalState.Approved => approved,
                ApprovalState.Rejected => rejected,
                _ => cancelled,
            }),
            Span(Class("min-w-0 truncate"), part.Title));

        // Keyed on the state, so the card is swapped for its outcome line once.
        return Div(Class("contents"),
            Each(() => new[] { part.State.Value }, s => s, s => s == ApprovalState.Waiting ? Card() : Outcome(s)));
    }
}
