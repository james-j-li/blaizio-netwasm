// New here (not in upstream Blaizio): every word BzChat shows or reads out, in one place, so an app can put the
// whole chat in its own language.
namespace BlaizioNw.Ui;

/// <summary>
/// The words <see cref="BzChat"/> uses: its own (the greeting, Retry, Copy reply, Stopped) and those of the parts it draws
/// (<see cref="BzPromptInput"/>, <see cref="BzToolCall"/>, <see cref="BzApproval"/>, <see cref="BzRunSummary"/>,
/// <see cref="BzChatView"/>, reasoning). Defaults are English; set the ones you translate with an object initializer,
/// <c>new ChatLabels { Retry = "Erneut versuchen", … }</c>, and give it to <see cref="BzChat.Labels"/>.
/// </summary>
public sealed class ChatLabels
{
    /// <summary>The English words (the defaults).</summary>
    public static ChatLabels English { get; } = new();

    // ---- the chat itself ----
    public string Greeting { get; init; } = "How can I help?";

    public string Suggestions { get; init; } = "Suggestions";

    public string Retry { get; init; } = "Retry";

    public string CopyReply { get; init; } = "Copy reply";

    public string Stopped { get; init; } = "Stopped";

    public string Error { get; init; } = "Something went wrong.";

    public string Reasoning { get; init; } = "Reasoning";

    // ---- prompt box ----
    public string Send { get; init; } = "Send";

    public string Stop { get; init; } = "Stop";

    public string Attach { get; init; } = "Attach files";

    // ---- tool calls ----
    public string ToolAwaitingApproval { get; init; } = "Awaiting approval";

    public string ToolRunning { get; init; } = "Running";

    public string ToolDone { get; init; } = "Done";

    public string ToolFailed { get; init; } = "Failed";

    public string ToolStopped { get; init; } = "Stopped";

    public string ToolStoppedResult { get; init; } = "Stopped before it returned";

    public string ToolSkipped { get; init; } = "Skipped";

    public string ToolSkippedResult { get; init; } = "Not run";

    public string ToolArguments { get; init; } = "Arguments";

    public string ToolResult { get; init; } = "Result";

    public string ToolWaiting { get; init; } = "Waiting for the result";

    public string ToolNone { get; init; } = "None";

    // ---- approvals ----
    public string Approve { get; init; } = "Approve";

    public string Reject { get; init; } = "Reject";

    public string Approved { get; init; } = "Approved";

    public string Rejected { get; init; } = "Rejected";

    public string NotAnswered { get; init; } = "Not answered";

    // ---- run summary ----
    public string RunDetails { get; init; } = "Run details";

    public string Guardrails { get; init; } = "Guardrails";

    public string GuardrailPassed { get; init; } = "passed";

    public string GuardrailBlocked { get; init; } = "blocked";

    // ---- views ----
    public string Expand { get; init; } = "Expand";

    public string ViewUnavailable { get; init; } = "This view is not available here";
}
