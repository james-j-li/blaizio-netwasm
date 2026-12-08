// New here (not in upstream Blaizio).
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Text that arrives a piece at a time: a model's reply. Keeps the text's line breaks, shows a caret
/// while <see cref="Streaming"/>, and sets <c>aria-busy</c> until it ends so a screen reader reads the
/// finished reply rather than every word. Bind <see cref="Text"/> to a signal that grows
/// (<see cref="ChatMessage.Text"/>).
/// </summary>
public sealed class BzStreamingText : Component
{
    /// <summary>The text so far. Usually live.</summary>
    public Prop<string> Text { get; set; } = "";

    /// <summary>More is coming: shows the caret. Usually live.</summary>
    public Prop<bool> Streaming { get; set; }

    internal const string BaseClasses =
        "bz-streaming-text min-w-0 whitespace-pre-wrap break-words leading-relaxed";

    internal const string CaretClasses =
        "bz-streaming-caret ms-0.5 inline-block h-[1.1em] w-[0.45em] translate-y-[0.15em] rounded-[1px] bg-current opacity-60 " +
        "animate-pulse motion-reduce:animate-none";

    protected override Node Build()
    {
        var (text, streaming) = (Text, Streaming);
        return Div(
            Attr("data-slot", "streaming-text"),
            Attr("data-streaming", () => streaming.Value ? "true" : null),
            Attr("aria-busy", () => streaming.Value ? "true" : null),
            Primitive.Splat(Attributes, BaseClasses),
            Html.Text(() => text.Value),
            When(() => streaming.Value, () => Span(Attr("data-slot", "streaming-caret"), Attr("aria-hidden", "true"), Class(CaretClasses))));
    }
}
