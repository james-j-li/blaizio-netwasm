// New here (not in upstream Blaizio): a reply as an ordered list of parts (text, reasoning, tool
// calls, approvals, views) and the updates a ChatResponder streams to build them. Plain classes and
// records, no reflection: tool arguments and results are strings the app formats itself.
using System;
using System.Threading;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>What a <see cref="ChatPart"/> is.</summary>
public enum ChatPartKind
{
    /// <summary>Answer text: a <see cref="TextPart"/>.</summary>
    Text,

    /// <summary>Visible reasoning: a <see cref="ReasoningPart"/>.</summary>
    Reasoning,

    /// <summary>A tool the model called: a <see cref="ToolCallPart"/>.</summary>
    ToolCall,

    /// <summary>A question for the person before the model goes on: an <see cref="ApprovalPart"/>.</summary>
    Approval,

    /// <summary>A chart, table or other rich result: a <see cref="ViewPart"/>.</summary>
    View,
}

/// <summary>Where a tool call is.</summary>
public enum ToolCallStatus
{
    /// <summary>Called, no result yet.</summary>
    Running,

    /// <summary>Returned a result.</summary>
    Done,

    /// <summary>Failed, or the reply failed before it returned.</summary>
    Error,

    /// <summary>The person pressed Stop (or the responder was cancelled) before it returned. Not a failure.</summary>
    Cancelled,

    /// <summary>
    /// Never ran: the approval it waited on was rejected (<see cref="ChatUpdate.ApprovalAsked(string, string, string?, string?)"/>
    /// with its call id), or the responder said so with <see cref="ChatUpdate.ToolSkipped"/>.
    /// </summary>
    Skipped,
}

/// <summary>Where an approval is.</summary>
public enum ApprovalState
{
    /// <summary>Asked, waiting for the person.</summary>
    Waiting,

    /// <summary>The person approved.</summary>
    Approved,

    /// <summary>The person rejected.</summary>
    Rejected,

    /// <summary>The reply ended (Stop, an error, or the responder finished) before an answer.</summary>
    Cancelled,
}

/// <summary>
/// One piece of a reply, in the order it arrived (<see cref="ChatMessage.Parts"/>). The changing
/// values are signals, so a part that streams updates only its own row.
/// </summary>
public abstract class ChatPart
{
    // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
    private static readonly NetWasm.UI.RenderLocal<int[]> s_next = new(() => new int[1]);

    private protected ChatPart(ChatPartKind kind)
    {
        Kind = kind;
        Id = "part-" + (++s_next.Value[0]).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Unique in the app; the transcript keys rows on it.</summary>
    public string Id { get; }

    public ChatPartKind Kind { get; }
}

/// <summary>A stretch of answer text. A text update after another kind of part starts a new one.</summary>
public sealed class TextPart : ChatPart
{
    public TextPart(string text = "")
        : base(ChatPartKind.Text) => Text = new Signal<string>(text);

    /// <summary>The text so far (tracked).</summary>
    public Signal<string> Text { get; }

    // The ChatMessage a ReplyContent slot sees for this part: the reply, with this part's text.
    internal ChatMessage? View { get; set; }
}

/// <summary>A stretch of visible reasoning, shown folded.</summary>
public sealed class ReasoningPart : ChatPart
{
    public ReasoningPart(string text = "")
        : base(ChatPartKind.Reasoning) => Text = new Signal<string>(text);

    /// <summary>The reasoning so far (tracked).</summary>
    public Signal<string> Text { get; }
}

/// <summary>
/// A tool the model called: its name, the arguments (often JSON, streamed), and the result once it
/// returns. The session also records it as a <see cref="ChatRunStepKind.Tool"/> step of the run.
/// </summary>
public sealed class ToolCallPart : ChatPart
{
    public ToolCallPart(string callId, string name, string arguments = "", DateTimeOffset? startedAt = null, string? parentId = null)
        : base(ChatPartKind.ToolCall)
    {
        CallId = callId ?? throw new ArgumentNullException(nameof(callId));
        Name = name ?? "";
        Arguments = new Signal<string>(arguments ?? "");
        StartedAt = startedAt ?? DateTimeOffset.UtcNow;
        ParentId = parentId;
    }

    /// <summary>The model's id for the call; tool updates name it.</summary>
    public string CallId { get; }

    /// <summary>The tool's name ("search_docs").</summary>
    public string Name { get; }

    /// <summary>The step this call belongs to in the run, if the responder said.</summary>
    public string? ParentId { get; }

    /// <summary>The arguments as the model wrote them (tracked; grows while they stream).</summary>
    public Signal<string> Arguments { get; }

    /// <summary>What the tool returned, or the error (tracked).</summary>
    public Signal<string?> Result { get; } = new(null);

    /// <summary>Running, done, failed, stopped or skipped (tracked).</summary>
    public Signal<ToolCallStatus> Status { get; } = new(ToolCallStatus.Running);

    public DateTimeOffset StartedAt { get; }

    /// <summary>When the call ended (tracked); null while it runs.</summary>
    public Signal<DateTimeOffset?> EndedAt { get; } = new(null);

    /// <summary>How long the call took (tracked); null while it runs.</summary>
    public TimeSpan? Duration => EndedAt.Value is { } end ? end - StartedAt : null;
}

/// <summary>
/// A question for the person ("Send the email?") that the responder waits on with
/// <see cref="ChatRequest.WaitForApprovalAsync"/>. <see cref="ChatSession.Approve"/> and
/// <see cref="ChatSession.Reject"/> answer it.
/// </summary>
public sealed class ApprovalPart : ChatPart
{
    public ApprovalPart(string approvalId, string title, string? detail = null)
        : base(ChatPartKind.Approval)
    {
        ApprovalId = approvalId ?? throw new ArgumentNullException(nameof(approvalId));
        Title = title ?? "";
        Detail = detail;
    }

    public string ApprovalId { get; }

    /// <summary>What is asked, as a short sentence.</summary>
    public string Title { get; }

    /// <summary>More about it: what will be sent, changed or spent.</summary>
    public string? Detail { get; }

    /// <summary>
    /// The tool call this approval gates, if the responder said: when the person rejects, the session
    /// ends that call as <see cref="ToolCallStatus.Skipped"/> (it never ran).
    /// </summary>
    public string? CallId { get; init; }

    /// <summary>Waiting, approved, rejected or cancelled (tracked).</summary>
    public Signal<ApprovalState> State { get; } = new(ApprovalState.Waiting);
}

/// <summary>
/// A rich result (a chart, a table, a summary card) the app draws: <see cref="ViewKind"/> names a
/// renderer registered in <see cref="ChatViews"/>, which receives <see cref="Spec"/>.
/// </summary>
public sealed class ViewPart : ChatPart
{
    public ViewPart(string viewKind, object spec, string? title = null)
        : base(ChatPartKind.View)
    {
        ViewKind = viewKind ?? throw new ArgumentNullException(nameof(viewKind));
        Spec = spec;
        Title = title;
    }

    /// <summary>The renderer's name in <see cref="ChatViews"/> ("chart", "table").</summary>
    public string ViewKind { get; }

    /// <summary>What the renderer draws: an object of the type it was registered for.</summary>
    public object Spec { get; }

    /// <summary>The card's title.</summary>
    public string? Title { get; }
}

/// <summary>
/// Something in a streamed reply other than text, reasoning and status. Made by the
/// <see cref="ChatUpdate"/> factories (<see cref="ChatUpdate.ToolStarted"/> and the rest); a
/// responder rarely names these types.
/// </summary>
public abstract record ChatEvent;

/// <summary>See <see cref="ChatUpdate.ToolStarted"/>.</summary>
public sealed record ChatToolStarted(string CallId, string Name, string Arguments, string? ParentId) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.ToolArgs"/>.</summary>
public sealed record ChatToolArgs(string CallId, string ArgumentsDelta) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.ToolEnded"/>.</summary>
public sealed record ChatToolEnded(string CallId, string? Result, bool IsError) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.ToolSkipped"/>.</summary>
public sealed record ChatToolSkipped(string CallId, string? Reason) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.ApprovalAsked(string, string, string?, string?)"/>.</summary>
public sealed record ChatApprovalAsked(string ApprovalId, string Title, string? Detail) : ChatEvent
{
    /// <summary>The tool call the approval gates: a rejection ends it as <see cref="ToolCallStatus.Skipped"/>.</summary>
    public string? CallId { get; init; }
}

/// <summary>See <see cref="ChatUpdate.View"/>.</summary>
public sealed record ChatViewShown(string ViewKind, object Spec, string? Title) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.Usage"/>.</summary>
public sealed record ChatUsage(string? Model, long? InputTokens, long? OutputTokens, long? CachedInputTokens) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.StepStarted"/>.</summary>
public sealed record ChatStepStarted(string Id, ChatRunStepKind Kind, string Name, string? Input, string? ParentId) : ChatEvent;

/// <summary>See <see cref="ChatUpdate.StepEnded"/> and <see cref="ChatUpdate.GuardrailEnded"/>.</summary>
public sealed record ChatStepEnded(string Id, string? Output, bool IsError, long? InputTokens, long? OutputTokens) : ChatEvent
{
    /// <summary>The step (a guardrail) worked and said no: it ends <see cref="ChatRunStepStatus.Blocked"/>. Ignored when <see cref="IsError"/>.</summary>
    public bool Blocked { get; init; }
}
