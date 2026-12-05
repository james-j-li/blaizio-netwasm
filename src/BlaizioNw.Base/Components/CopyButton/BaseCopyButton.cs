using System;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// A button that copies text to the clipboard: <see cref="Value"/>, or the text of the element
/// <see cref="From"/> selects. The write happens in ts/clipboard.ts during the click itself
/// (Firefox and Safari refuse a write once the click's activation has passed); C# only hears the
/// outcome. Then <c>data-copy-state</c> reads <c>copied</c> or <c>failed</c> for two seconds and a
/// polite status region announces it.
/// </summary>
/// <remarks>
/// The button and its status region are two elements, so the root is a box-less wrapper
/// (<c>display: contents</c>).
/// </remarks>
public sealed class BaseCopyButton : Component
{
    private static readonly TimeSpan FeedbackDuration = TimeSpan.FromSeconds(2);

    /// <summary>The text to copy.</summary>
    public string? Value { get; set; }

    /// <summary>A CSS selector for the element whose text is copied, when there is no <see cref="Value"/>.</summary>
    public string? From { get; set; }

    public string? AriaLabel { get; set; } = "Copy";

    public string CopiedLabel { get; set; } = "Copied";

    public string FailedLabel { get; set; } = "Copy failed";

    /// <summary>Called with the outcome of each copy.</summary>
    public Action<bool>? OnCopied { get; set; }

    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal static readonly Context<IReadOnlySignal<bool?>?> StateContext = new("BlaizioNw.CopyButton", null);

    /// <summary>
    /// The outcome being shown (tracked): <see langword="true"/> copied, <see langword="false"/>
    /// failed, <see langword="null"/> idle. Read it while building <see cref="RenderAs"/> or
    /// <see cref="ChildContent"/> to swap an icon.
    /// </summary>
    public static IReadOnlySignal<bool?>? CurrentState => Use(StateContext);

    internal const string ClipStyle =
        "position:absolute;border:0;width:1px;height:1px;padding:0;margin:-1px;overflow:hidden;" +
        "clip:rect(0,0,0,0);white-space:nowrap;clip-path:inset(50%);";

    protected override Node Build()
    {
        var token = UseId("bz-copy");
        var copied = new Signal<bool?>(null);
        Provide(StateContext, copied);
        var onCopied = OnCopied;
        var (copiedLabel, failedLabel) = (CopiedLabel, FailedLabel);
        CancellationTokenSource? reset = null;

        void Result(bool ok)
        {
            reset?.Cancel();
            var mine = reset = new CancellationTokenSource();
            copied.Value = ok;
            onCopied?.Invoke(ok);
            _ = ClearLater(mine.Token);
        }

        async Task ClearLater(CancellationToken ct)
        {
            try
            {
                await Task.Delay(FeedbackDuration, ct);
            }
            catch (TaskCanceledException)
            {
                return; // a newer copy took over the feedback
            }

            Scheduler.Batch(() => copied.Value = null);
        }

        var scripts = BzScripts.Current;
        IBzScriptHandle? handle = null;
        OnMount(() => handle = scripts.Create("clipboard", "register", new BzArgs()
            .String(token)
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method == "OnCopyResult")
                {
                    Result(args[0].AsBool());
                }
            }))));
        OnCleanup(() =>
        {
            reset?.Cancel();
            scripts.Call("clipboard", "unregister", new BzArgs().String(token));
            handle?.Dispose();
        });

        Content[] attrs =
        [
            Attr("data-bz-copy", token),
            Value is null ? Spread() : Attr("data-bz-copy-text", Value),
            Value is null && From is not null ? Attr("data-bz-copy-from", From) : Spread(),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            Attr("data-copy-state", () => copied.Value switch { true => "copied", false => "failed", null => null }),
            RenderAs is null ? Attr("type", "button") : Spread(),
            Splat(Attributes),
        ];
        return Contents.Of([], new Slot(() => new Content[]
        {
            Primitive.Render("button", attrs, ChildContent is null ? (Content?)null : ChildContent, RenderAs),
            Span(Attr("role", "status"), Style(ClipStyle),
                Text(() => copied.Value switch { true => copiedLabel, false => failedLabel, null => "" })),
        }));
    }
}
