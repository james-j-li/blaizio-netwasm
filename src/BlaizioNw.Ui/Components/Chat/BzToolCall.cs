// New here (not in upstream Blaizio): a tool call in an agent's reply, drawn from a ToolCallPart.
using System;
using System.Globalization;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// One tool call as a compact row: the tool's icon and name, its status (the name shimmers while it
/// runs, as a running <see cref="BzTraceLine"/> does; a failed call turns destructive; a stopped call
/// is neutral, with a dashed border and a stop icon; a skipped call, one that never ran because its
/// approval was rejected, is neutral and says "Skipped") and how long it took. The row opens to show the arguments and the result in code blocks. <see cref="BzChat"/>
/// draws one for every <see cref="ToolCallPart"/>; on its own, give it a part and update the part's
/// signals.
/// </summary>
public sealed class BzToolCall : Component
{
    /// <summary>The call to show. Required.</summary>
    public ToolCallPart? Part { get; set; }

    /// <summary>Start open.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>
    /// The call waits for the person to approve it (an approval that names its call id is waiting): a
    /// running call then says <see cref="AwaitingApprovalLabel"/> and does not shimmer.
    /// <see cref="BzChat"/> sets it.
    /// </summary>
    public Prop<bool> AwaitingApproval { get; set; }

    public string AwaitingApprovalLabel { get; set; } = "Awaiting approval";

    /// <summary>The status words, for another language: running, done, failed.</summary>
    public string RunningLabel { get; set; } = "Running";

    public string DoneLabel { get; set; } = "Done";

    public string ErrorLabel { get; set; } = "Failed";

    /// <summary>The status of a call the person stopped (<see cref="ToolCallStatus.Cancelled"/>).</summary>
    public string StoppedLabel { get; set; } = "Stopped";

    /// <summary>Shown in place of the result of a call that was stopped before it returned.</summary>
    public string StoppedResultLabel { get; set; } = "Stopped before it returned";

    /// <summary>The status of a call that never ran (<see cref="ToolCallStatus.Skipped"/>).</summary>
    public string SkippedLabel { get; set; } = "Skipped";

    /// <summary>Shown in place of the result of a call that never ran, when no reason was given.</summary>
    public string SkippedResultLabel { get; set; } = "Not run";

    public string ArgumentsLabel { get; set; } = "Arguments";

    public string ResultLabel { get; set; } = "Result";

    /// <summary>Shown in place of the result while the call runs.</summary>
    public string WaitingLabel { get; set; } = "Waiting for the result";

    /// <summary>Shown for a section with nothing in it. Defaults to "None".</summary>
    public string NoneLabel { get; set; } = "None";

    internal const string BaseClasses =
        "bz-tool-call w-full min-w-0 rounded-lg border bg-background text-sm " +
        "data-[status=error]:border-destructive/30 data-[status=cancelled]:border-dashed data-[status=skipped]:border-dashed";

    internal const string TriggerClasses =
        "bz-tool-call-trigger group/tool-call flex w-full min-w-0 cursor-pointer items-center gap-2 rounded-[inherit] px-3 py-2 " +
        "text-start text-muted-foreground outline-none transition-colors hover:bg-muted/50 " +
        "focus-visible:ring-[3px] focus-visible:ring-ring/50";

    internal const string NameClasses =
        "bz-tool-call-name min-w-0 truncate font-mono text-xs font-medium text-foreground " +
        "group-data-[status=running]/tool-call-root:shimmer group-data-[status=error]/tool-call-root:text-destructive " +
        "group-data-[status=cancelled]/tool-call-root:text-muted-foreground group-data-[status=skipped]/tool-call-root:text-muted-foreground";

    internal const string StatusClasses =
        "bz-tool-call-status inline-flex shrink-0 items-center gap-1 text-xs text-muted-foreground " +
        "group-data-[status=running]/tool-call-root:shimmer group-data-[status=error]/tool-call-root:text-destructive";

    protected override Node Build()
    {
        var part = Part ?? throw new InvalidOperationException("BzToolCall needs a Part.");
        var (running, done, failed, stopped) = (RunningLabel, DoneLabel, ErrorLabel, StoppedLabel);
        var (argumentsLabel, resultLabel, waiting, stoppedResult) = (ArgumentsLabel, ResultLabel, WaitingLabel, StoppedResultLabel);
        var (skipped, skippedResult) = (SkippedLabel, SkippedResultLabel);
        var (awaiting, awaitingLabel) = (AwaitingApproval, AwaitingApprovalLabel);
        var none = NoneLabel;
        bool Awaiting() => part.Status.Value == ToolCallStatus.Running && awaiting.Value;

        string StatusText() => part.Status.Value switch
        {
            ToolCallStatus.Running => Awaiting() ? awaitingLabel : running,
            ToolCallStatus.Error => failed,
            ToolCallStatus.Cancelled => stopped,
            ToolCallStatus.Skipped => skipped,
            _ => done,
        };

        // Tracked: the line follows the call (Waiting, then Stopped or Not run).
        string NoResult() => part.Status.Value switch
        {
            ToolCallStatus.Running => awaiting.Value ? awaitingLabel : waiting,
            ToolCallStatus.Cancelled => stoppedResult,
            ToolCallStatus.Skipped => skippedResult,
            _ => none,
        };

        Node Section(string label, Func<string?> code, bool result) => Div(
            Attr("data-slot", result ? "tool-call-result" : "tool-call-arguments"),
            Class("flex min-w-0 flex-col gap-1.5"),
            Div(Class("text-xs font-medium text-muted-foreground"), label),
            When(
                () => code() is { Length: > 0 },
                () =>
                {
                    var first = code()!.TrimStart();
                    var json = first.StartsWith("{", StringComparison.Ordinal) || first.StartsWith("[", StringComparison.Ordinal);
                    return new BzCodeBlock
                    {
                        Size = CodeBlockSize.Sm,
                        DefaultWrap = true,
                        Variant = result && part.Status.Peek() == ToolCallStatus.Error ? CodeBlockVariant.Destructive : CodeBlockVariant.Default,
                        ChildContent = new Slot(() => new BzCodeBlockContent
                        {
                            Code = new Prop<string?>(code),
                            Language = json ? "json" : null,
                            Attributes = [Class("max-h-60 px-3 py-2")],
                        }),
                    }.Render();
                },
                () => Div(Class("text-xs text-muted-foreground"), result ? Text(NoResult) : Text(none))));

        return Div(
            Attr("data-slot", "tool-call"),
            Attr("data-name", part.Name),
            Attr("data-status", () => Awaiting() ? "awaiting-approval" : BzButton.Kebab(part.Status.Value)),
            Primitive.Splat(Attributes, BaseClasses + " group/tool-call-root"),
            new BzCollapsible
            {
                DefaultOpen = DefaultOpen,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzCollapsibleTrigger
                    {
                        Attributes = [Class(TriggerClasses), Attr("data-slot", "tool-call-trigger")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzIcon { Icon = BzGlyphs.Tool, Attributes = [Class("size-4 shrink-0"), Attr("aria-hidden", "true")] },
                            Span(Attr("data-slot", "tool-call-name"), Class(NameClasses), part.Name),
                            Span(Attr("data-slot", "tool-call-status"), Class(StatusClasses),
                                When(() => part.Status.Value == ToolCallStatus.Error, () => new BzIcon { Icon = BzGlyphs.AlertCircle, Attributes = [Class("size-3.5"), Attr("aria-hidden", "true")] }.Render()),
                                When(() => part.Status.Value == ToolCallStatus.Cancelled, () => new BzIcon { Icon = BzGlyphs.Stop, Attributes = [Class("size-3"), Attr("aria-hidden", "true")] }.Render()),
                                When(() => part.Status.Value == ToolCallStatus.Skipped, () => new BzIcon { Icon = BzGlyphs.CircleDashed, Attributes = [Class("size-3.5"), Attr("aria-hidden", "true")] }.Render()),
                                Text(StatusText)),
                            Span(Attr("data-slot", "tool-call-duration"), Class("ms-auto shrink-0 text-xs tabular-nums text-muted-foreground"),
                                Text(() => part.Duration is { } d ? ChatFormat.Duration(d) : "")),
                            new BzIcon
                            {
                                Icon = BzGlyphs.ChevronRight,
                                Attributes = [Class("size-3.5 shrink-0 transition-transform rtl:-scale-x-100 group-aria-expanded/tool-call:rotate-90 group-aria-expanded/tool-call:rtl:scale-x-100")],
                            },
                        }),
                    },
                    new BzCollapsibleContent
                    {
                        ChildContent = new Slot(() => Div(
                            Attr("data-slot", "tool-call-detail"),
                            Class("flex min-w-0 flex-col gap-3 border-t px-3 py-3"),
                            Section(argumentsLabel, () => part.Arguments.Value, false),
                            Section(resultLabel, () => part.Result.Value, true))),
                    },
                }),
            }.Render());
    }
}

internal static partial class ChatFormat
{
    /// <summary>A short duration: "420 ms", "1.2 s", "2 min 5 s".</summary>
    public static string Duration(TimeSpan span)
    {
        var ms = span.TotalMilliseconds;
        if (ms < 1000)
        {
            return Math.Max(0, Math.Round(ms)).ToString("0", CultureInfo.InvariantCulture) + " ms";
        }

        if (ms < 60_000)
        {
            return (ms / 1000).ToString(ms < 10_000 ? "0.0" : "0", CultureInfo.InvariantCulture) + " s";
        }

        var minutes = (int)(ms / 60_000);
        var seconds = (int)Math.Round((ms - minutes * 60_000) / 1000);
        return minutes.ToString(CultureInfo.InvariantCulture) + " min" + (seconds > 0 ? " " + seconds.ToString(CultureInfo.InvariantCulture) + " s" : "");
    }

    /// <summary>A compact count: "999", "1.8k", "12k", "1.2M".</summary>
    public static string Count(long n) => n switch
    {
        < 1000 => n.ToString(CultureInfo.InvariantCulture),
        < 10_000 => (n / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "k",
        < 1_000_000 => Math.Round(n / 1000.0).ToString("0", CultureInfo.InvariantCulture) + "k",
        _ => (n / 1_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M",
    };
}
