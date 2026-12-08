// New here (not in upstream Blaizio): the AI building blocks' "the model is working" parts.
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A "the model is working" indicator: three pulsing dots and a label, in a polite status region so a
/// screen reader hears the label once. <see cref="Label"/> may be live, to show what the model is doing
/// ("Searching the docs"). The dots stand still under reduced motion.
/// </summary>
public sealed class BzThinking : Component
{
    /// <summary>The text beside the dots. Defaults to "Thinking". May be live.</summary>
    public Prop<string> Label { get; set; } = "Thinking";

    internal const string BaseClasses =
        "bz-thinking inline-flex items-center gap-2 text-sm text-muted-foreground";

    internal const string DotClasses =
        "size-1.5 rounded-full bg-current animate-bounce motion-reduce:animate-none";

    protected override Node Build()
    {
        var label = Label;
        return Div(
            Attr("data-slot", "thinking"),
            Attr("role", "status"),
            Attr("aria-live", "polite"),
            Primitive.Splat(Attributes, BaseClasses),
            Span(Attr("data-slot", "thinking-dots"), Attr("aria-hidden", "true"), Class("inline-flex items-center gap-1"),
                Span(Class(DotClasses + " [animation-delay:-0.3s]")),
                Span(Class(DotClasses + " [animation-delay:-0.15s]")),
                Span(Class(DotClasses))),
            Span(Attr("data-slot", "thinking-label"), Class("animate-pulse motion-reduce:animate-none"), Text(() => label.Value)));
    }
}

/// <summary>
/// The model's visible reasoning, folded under a trigger ("Reasoning") that opens it. Closed by default:
/// the answer is what most readers want. The content keeps the text's line breaks.
/// </summary>
public sealed class BzReasoning : Component
{
    /// <summary>The trigger's text. Defaults to "Reasoning". May be live ("Thought for 4 s").</summary>
    public Prop<string> Label { get; set; } = "Reasoning";

    public bool DefaultOpen { get; set; }

    /// <summary>The reasoning text. May be live, to stream.</summary>
    public Prop<string> Text { get; set; } = "";

    internal const string TriggerClasses =
        "bz-reasoning-trigger group/reasoning inline-flex items-center gap-1 rounded-md text-xs font-medium text-muted-foreground " +
        "outline-none hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50";

    internal const string ContentClasses =
        "bz-reasoning-content mt-2 border-s-2 ps-3 text-xs leading-relaxed whitespace-pre-wrap text-muted-foreground";

    protected override Node Build()
    {
        var (label, text) = (Label, Text);
        return new BzCollapsible
        {
            DefaultOpen = DefaultOpen,
            Attributes = [Attr("data-slot", "reasoning"), Primitive.Splat(Attributes, "bz-reasoning min-w-0")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzCollapsibleTrigger
                {
                    Attributes = [Class(TriggerClasses)],
                    ChildContent = new Slot(() => new Content[]
                    {
                        Html.Text(() => label.Value),
                        new BzIcon
                        {
                            Icon = BzGlyphs.ChevronDown,
                            Attributes = [Class("size-3.5 transition-transform group-data-[state=open]/reasoning:rotate-180")],
                        },
                    }),
                },
                new BzCollapsibleContent
                {
                    ChildContent = new Slot(() => Div(Class(ContentClasses), Html.Text(() => text.Value))),
                },
            }),
        }.Render();
    }
}
