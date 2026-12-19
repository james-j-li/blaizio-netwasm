// New here (not in upstream Blaizio): the state behind BzChat. Provider-agnostic on purpose: the
// library holds no model SDK, key or endpoint. An app hands ChatSession a ChatResponder, a function
// that streams the reply to a conversation, and wires it to any model it likes (its own server,
// Microsoft.Extensions.AI's IChatClient, a local model, a canned script for tests).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>Who wrote a chat message.</summary>
public enum ChatRole
{
    /// <summary>The person using the app.</summary>
    User,

    /// <summary>The model's reply.</summary>
    Assistant,

    /// <summary>Instructions for the model. Sent to the responder, not shown in the transcript.</summary>
    System,
}

/// <summary>Where a message is in its life.</summary>
public enum ChatMessageState
{
    /// <summary>Asked for, nothing arrived yet: the transcript shows the thinking indicator.</summary>
    Pending,

    /// <summary>Text is arriving.</summary>
    Streaming,

    /// <summary>Complete. User messages start here.</summary>
    Done,

    /// <summary>The person pressed Stop: what arrived is kept.</summary>
    Stopped,

    /// <summary>The responder threw: <see cref="ChatMessage.Error"/> says why.</summary>
    Error,
}

/// <summary>
/// A file sent with a message: its name, size and type for the transcript, and the picked
/// <see cref="File"/> (null for history loaded from elsewhere) for the responder to read.
/// </summary>
public sealed record ChatAttachment(string Name, long Size, string ContentType, BzFile? File = null)
{
    /// <summary>An attachment for a file the person picked or dropped.</summary>
    public static ChatAttachment From(BzFile file) => new(file.Name, file.Size, file.ContentType, file);
}

/// <summary>What the person submitted from a <see cref="BzPromptInput"/>: the text and the files.</summary>
public sealed record ChatPrompt(string Text, IReadOnlyList<ChatAttachment> Attachments)
{
    /// <summary>A prompt with text only.</summary>
    public ChatPrompt(string text)
        : this(text, Array.Empty<ChatAttachment>())
    {
    }
}

/// <summary>
/// One piece of a streamed reply. <see cref="Text"/> is appended to the answer, <see cref="Thinking"/>
/// to the model's visible reasoning, and <see cref="Status"/> replaces the activity line the thinking
/// indicator shows ("Searching the docs", "Reading report.pdf"). A plain string converts to text, so a
/// responder can <c>yield return "word ";</c>. The static factories make the other kinds of update:
/// tool calls (<see cref="ToolStarted"/>, <see cref="ToolArgs"/>, <see cref="ToolEnded"/>), an
/// approval (<see cref="ApprovalAsked(string, string, string?)"/>), a tool that will not run (<see cref="ToolSkipped"/>), a rich result (<see cref="View"/>), token counts
/// (<see cref="Usage"/>) and steps of the run (<see cref="StepStarted"/>, <see cref="StepEnded"/>, and
/// guardrails with <see cref="GuardrailStarted"/> and <see cref="GuardrailEnded"/>).
/// </summary>
public sealed record ChatUpdate(string? Text = null, string? Thinking = null, string? Status = null)
{
    /// <summary>A tool call, an approval, a view, usage or a step; null for a text-only update. Applied after <see cref="Text"/>.</summary>
    public ChatEvent? Event { get; init; }

    public static implicit operator ChatUpdate(string text) => new(text);

    /// <summary>The model called a tool: adds a running tool card, and a Tool step to the run (under <paramref name="parentId"/>).</summary>
    public static ChatUpdate ToolStarted(string callId, string name, string arguments = "", string? parentId = null) =>
        new() { Event = new ChatToolStarted(callId, name, arguments ?? "", parentId) };

    /// <summary>More of a tool call's arguments, as the model streams them.</summary>
    public static ChatUpdate ToolArgs(string callId, string argumentsDelta) =>
        new() { Event = new ChatToolArgs(callId, argumentsDelta ?? "") };

    /// <summary>A tool returned <paramref name="result"/>, or failed with it when <paramref name="isError"/>.</summary>
    public static ChatUpdate ToolEnded(string callId, string? result, bool isError = false) =>
        new() { Event = new ChatToolEnded(callId, result, isError) };

    /// <summary>
    /// Asks the person before going on: shows Approve and Reject. Then wait for the answer with
    /// <see cref="ChatRequest.WaitForApprovalAsync"/>.
    /// </summary>
    public static ChatUpdate ApprovalAsked(string approvalId, string title, string? detail = null) =>
        new() { Event = new ChatApprovalAsked(approvalId, title, detail) };

    /// <summary>
    /// Asks the person before running the tool call <paramref name="callId"/> (started with
    /// <see cref="ToolStarted"/>, before or after this): when they reject, the session ends that call
    /// as <see cref="ToolCallStatus.Skipped"/> and its step as <see cref="ChatRunStepStatus.Skipped"/>,
    /// so it never shows as done. Wait for the answer with <see cref="ChatRequest.WaitForApprovalAsync"/>,
    /// and do not run the tool when it is false.
    /// </summary>
    public static ChatUpdate ApprovalAsked(string approvalId, string title, string? detail, string? callId) =>
        new() { Event = new ChatApprovalAsked(approvalId, title, detail) { CallId = callId } };

    /// <summary>
    /// A tool call that was started (<see cref="ToolStarted"/>) will not run: ends it as
    /// <see cref="ToolCallStatus.Skipped"/>, with <paramref name="reason"/> as its result.
    /// </summary>
    public static ChatUpdate ToolSkipped(string callId, string? reason = null) =>
        new() { Event = new ChatToolSkipped(callId, reason) };

    /// <summary>Shows a rich result: <paramref name="kind"/> names a renderer registered in <see cref="ChatViews"/>, which draws <paramref name="spec"/>.</summary>
    public static ChatUpdate View(string kind, object spec, string? title = null) =>
        new() { Event = new ChatViewShown(kind, spec, title) };

    /// <summary>The model and token counts. Several add up (one per model call); the latest model name wins.</summary>
    public static ChatUpdate Usage(string? model = null, long? inputTokens = null, long? outputTokens = null, long? cachedInputTokens = null) =>
        new() { Event = new ChatUsage(model, inputTokens, outputTokens, cachedInputTokens) };

    /// <summary>Starts a step of your own in the run record (a model call, a sub-agent); end it with <see cref="StepEnded"/>.</summary>
    public static ChatUpdate StepStarted(string id, ChatRunStepKind kind, string name, string? input = null, string? parentId = null) =>
        new() { Event = new ChatStepStarted(id, kind, name, input, parentId) };

    /// <summary>Ends a step started with <see cref="StepStarted"/>.</summary>
    public static ChatUpdate StepEnded(string id, string? output = null, bool isError = false, long? inputTokens = null, long? outputTokens = null) =>
        new() { Event = new ChatStepEnded(id, output, isError, inputTokens, outputTokens) };

    /// <summary>
    /// Starts a guardrail (a policy or safety check on the input or the output): a
    /// <see cref="ChatRunStepKind.Guardrail"/> step named <paramref name="name"/>. End it with <see cref="GuardrailEnded"/>.
    /// </summary>
    public static ChatUpdate GuardrailStarted(string id, string name, string? input = null, string? parentId = null) =>
        StepStarted(id, ChatRunStepKind.Guardrail, name, input, parentId);

    /// <summary>
    /// Ends a guardrail: <paramref name="passed"/> ends it <see cref="ChatRunStepStatus.Done"/>, otherwise
    /// <see cref="ChatRunStepStatus.Blocked"/>, with <paramref name="output"/> saying why. A check that
    /// crashed is an error instead: end it with <see cref="StepEnded"/> and <c>isError: true</c>.
    /// </summary>
    public static ChatUpdate GuardrailEnded(string id, bool passed, string? output = null) =>
        new() { Event = new ChatStepEnded(id, output, false, null, null) { Blocked = !passed } };
}

/// <summary>What a <see cref="ChatResponder"/> answers: the conversation so far, oldest first, ending with the person's latest message.</summary>
public sealed class ChatRequest
{
    private readonly Dictionary<string, TaskCompletionSource<bool>> _approvals = new(StringComparer.Ordinal);
    private bool _ended;

    public ChatRequest(IReadOnlyList<ChatMessage> messages) => Messages = messages;

    /// <summary>Every message before the reply being written, system messages included.</summary>
    public IReadOnlyList<ChatMessage> Messages { get; }

    /// <summary>The person's latest message: the one being answered.</summary>
    public ChatMessage? Prompt => Messages.LastOrDefault(m => m.Role == ChatRole.User);

    /// <summary>
    /// Waits for the person to answer the approval asked with <see cref="ChatUpdate.ApprovalAsked(string, string, string?)"/>:
    /// true for Approve, false for Reject. Cancelled when <paramref name="cancellationToken"/> is (pass
    /// the responder's token, so Stop ends the wait) and when the reply ends without an answer. Yield the
    /// ApprovalAsked update first: an id this reply never asked fails at once with an
    /// <see cref="InvalidOperationException"/> instead of waiting for an answer that cannot come.
    /// </summary>
    public Task<bool> WaitForApprovalAsync(string approvalId, CancellationToken cancellationToken = default)
    {
        if (!_approvals.TryGetValue(approvalId ?? throw new ArgumentNullException(nameof(approvalId)), out var source))
        {
            return Task.FromException<bool>(new InvalidOperationException(
                $"No approval \"{approvalId}\" was asked in this reply. Yield ChatUpdate.ApprovalAsked(\"{approvalId}\", ...) before waiting for it."));
        }

        if (source.Task.IsCompleted || !cancellationToken.CanBeCanceled)
        {
            return source.Task;
        }

        return WaitAsync(source.Task, cancellationToken);

        static async Task<bool> WaitAsync(Task<bool> answer, CancellationToken ct)
        {
            var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (ct.Register(() => cancelled.TrySetCanceled(ct)))
            {
                var first = await Task.WhenAny(answer, cancelled.Task);
                return await first;
            }
        }
    }

    // The session shows the approval: from now on the responder may wait for it.
    internal void Ask(string approvalId)
    {
        if (!_approvals.ContainsKey(approvalId))
        {
            var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_ended)
            {
                source.TrySetCanceled();
            }

            _approvals[approvalId] = source;
        }
    }

    internal void Answer(string approvalId, bool approved)
    {
        if (_approvals.TryGetValue(approvalId, out var source))
        {
            source.TrySetResult(approved);
        }
    }

    // The reply ended: every approval still waiting is cancelled, so no wait outlives it.
    internal void End()
    {
        _ended = true;
        foreach (var source in _approvals.Values)
        {
            source.TrySetCanceled();
        }
    }
}

/// <summary>
/// Streams the reply to <paramref name="request"/>. Wire it to your model; stop early when
/// <paramref name="cancellationToken"/> is cancelled (the person pressed Stop). Throwing shows the
/// exception's message on the reply, with a Retry button. Never put a model key in browser code: call
/// your own server, which holds it.
/// </summary>
public delegate IAsyncEnumerable<ChatUpdate> ChatResponder(ChatRequest request, CancellationToken cancellationToken);

/// <summary>
/// One message in a <see cref="ChatSession"/>. Its text, reasoning, parts and state are signals, so a
/// reply that streams in updates only its own bubble.
/// </summary>
public sealed class ChatMessage
{
    // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
    private static readonly NetWasm.UI.RenderLocal<int[]> s_next = new(() => new int[1]);

    public ChatMessage(ChatRole role, string text = "", IReadOnlyList<ChatAttachment>? attachments = null, string? id = null)
    {
        text ??= "";
        Role = role;
        Id = id ?? "msg-" + (++s_next.Value[0]).ToString(System.Globalization.CultureInfo.InvariantCulture);
        CreatedAt = DateTimeOffset.Now;
        Text = new Signal<string>(text);
        Thinking = new Signal<string>("");
        Status = new Signal<string?>(null);
        Error = new Signal<string?>(null);
        Attachments = attachments ?? Array.Empty<ChatAttachment>();
        State = new Signal<ChatMessageState>(ChatMessageState.Done);
        Parts = new Signal<IReadOnlyList<ChatPart>>(text.Length > 0 ? new ChatPart[] { new TextPart(text) } : Array.Empty<ChatPart>());
    }

    // The reply as one of its text parts shows it to a ReplyContent slot: everything shared, but Text
    // is that part's text.
    private ChatMessage(ChatMessage reply, TextPart part)
    {
        Role = reply.Role;
        Id = reply.Id;
        CreatedAt = reply.CreatedAt;
        Text = part.Text;
        Thinking = reply.Thinking;
        Status = reply.Status;
        Error = reply.Error;
        Attachments = reply.Attachments;
        State = reply.State;
        Parts = reply.Parts;
        Run = reply.Run;
    }

    /// <summary>Unique in the session; the transcript keys rows and scroll targets on it.</summary>
    public string Id { get; }

    public ChatRole Role { get; }

    /// <summary>When the message was created.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>The message text (tracked): every text part, joined. Grows while the reply streams.</summary>
    public Signal<string> Text { get; }

    /// <summary>The model's visible reasoning, if the responder sends any (tracked): every reasoning part, joined.</summary>
    public Signal<string> Thinking { get; }

    /// <summary>What the model is doing right now, shown beside the thinking indicator (tracked). Cleared when the reply ends.</summary>
    public Signal<string?> Status { get; }

    /// <summary>Where the message is in its life (tracked).</summary>
    public Signal<ChatMessageState> State { get; }

    /// <summary>Why the reply failed, when <see cref="State"/> is <see cref="ChatMessageState.Error"/> (tracked).</summary>
    public Signal<string?> Error { get; }

    /// <summary>
    /// The reply's pieces in the order they arrived (tracked): text, reasoning, tool calls, approvals
    /// and views. A message made with text starts with one <see cref="TextPart"/>.
    /// </summary>
    public Signal<IReadOnlyList<ChatPart>> Parts { get; }

    /// <summary>
    /// Whether <see cref="Text"/> is still being written (tracked): the reply streams and this text is
    /// its newest part. In a <see cref="BzChat.ReplyContent"/> slot, read it in a lambda to show a caret
    /// (<c>Streaming = new Prop&lt;bool&gt;(() =&gt; m.TextStreaming)</c>): an earlier text part of a
    /// reply that went on to call a tool is finished, though the reply still streams.
    /// </summary>
    public bool TextStreaming =>
        State.Value == ChatMessageState.Streaming
        && (Parts.Value is not { Count: > 1 } parts || (parts[parts.Count - 1] is TextPart last && ReferenceEquals(last.Text, Text)));

    /// <summary>The record of the reply (model, tokens, timings, steps); null for the person's messages and loaded history.</summary>
    public ChatRun? Run { get; internal set; }

    /// <summary>Files sent with the message.</summary>
    public IReadOnlyList<ChatAttachment> Attachments { get; }

    /// <summary>The text as it stands, untracked: for a responder building the model's input.</summary>
    public string Content => Text.Peek();

    internal ChatMessage ViewOf(TextPart part) => part.View ??= new ChatMessage(this, part);

    // Streamed text grows in builders: a chunk is appended, not copied with the whole text (twice:
    // the part's and the message's), which made a long reply quadratic. The signals get the text when
    // the session publishes it (before it waits for the next update, and when the reply ends), so a
    // burst of chunks that arrived together costs one string. While the reply has one text part, the
    // message's Text and the part's share that string.
    private Growing? _text, _thinking, _textPart, _thinkingPart;

    internal void AppendText(string text)
    {
        if (Parts.Peek() is not { Count: > 0 } parts || parts[parts.Count - 1] is not TextPart last
            || !ReferenceEquals(_textPart?.Target, last.Text))
        {
            PublishText();
            if (Parts.Peek() is { Count: > 0 } now && now[now.Count - 1] is TextPart existing)
            {
                last = existing;
            }
            else
            {
                last = new TextPart();
                AddPart(last);
            }

            _textPart = new Growing(last.Text);
        }

        _textPart.Append(text);
        (_text ??= new Growing(Text)).Append(text);
    }

    internal void AppendReasoning(string text)
    {
        if (Parts.Peek() is not { Count: > 0 } parts || parts[parts.Count - 1] is not ReasoningPart last
            || !ReferenceEquals(_thinkingPart?.Target, last.Text))
        {
            PublishText();
            if (Parts.Peek() is { Count: > 0 } now && now[now.Count - 1] is ReasoningPart existing)
            {
                last = existing;
            }
            else
            {
                last = new ReasoningPart();
                AddPart(last);
            }

            _thinkingPart = new Growing(last.Text);
        }

        _thinkingPart.Append(text);
        (_thinking ??= new Growing(Thinking)).Append(text);
    }

    // Gives the signals the text appended since the last publish.
    internal void PublishText()
    {
        var part = _textPart?.Publish();
        if (part is not null && _text is { } all && all.Length == part.Length)
        {
            // One text part: the message's text is the part's text, the same string.
            all.Publish(part);
        }
        else
        {
            _text?.Publish();
        }

        _thinkingPart?.Publish();
        _thinking?.Publish();
    }

    // Publishes, and lets the builders go: the reply has ended.
    internal void EndText()
    {
        PublishText();
        (_text, _thinking, _textPart, _thinkingPart) = (null, null, null, null);
    }

    private sealed class Growing(Signal<string> target)
    {
        private readonly System.Text.StringBuilder _builder = new(target.Peek());
        private bool _dirty;

        public Signal<string> Target => target;

        public int Length => _builder.Length;

        public void Append(string text)
        {
            _builder.Append(text);
            _dirty = true;
        }

        // The new text, or null when nothing was appended since the last publish.
        public string? Publish(string? same = null)
        {
            if (!_dirty)
            {
                return null;
            }

            _dirty = false;
            var text = same ?? _builder.ToString();
            target.Value = text;
            return text;
        }
    }

    internal void AddPart(ChatPart part) => Parts.Value = Parts.Peek().Append(part).ToArray();

    internal T? FindPart<T>(Func<T, bool> match)
        where T : ChatPart
    {
        var parts = Parts.Peek();
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            if (parts[i] is T part && match(part))
            {
                return part;
            }
        }

        return null;
    }
}

/// <summary>
/// A conversation and its streaming reply: the model behind <see cref="BzChat"/>. Send a prompt and the
/// session appends the person's message and a pending reply, runs the <see cref="ChatResponder"/>, and
/// streams its updates into the reply's parts. Stop cancels it; Retry runs it again. Each reply also
/// gets a <see cref="ChatRun"/>: the session times it and records its tool calls and approvals as
/// steps. Usable without BzChat, to drive your own transcript.
/// </summary>
public sealed class ChatSession
{
    private readonly Signal<bool> _busy = new(false);
    private CancellationTokenSource? _run;
    private ChatMessage? _reply;
    private ChatRequest? _request;

    public ChatSession(ChatResponder responder, IEnumerable<ChatMessage>? history = null)
    {
        Responder = responder ?? throw new ArgumentNullException(nameof(responder));
        Messages = new Signal<IReadOnlyList<ChatMessage>>(history?.ToArray() ?? Array.Empty<ChatMessage>());
    }

    /// <summary>Answers each prompt. May be swapped between replies (another model, say).</summary>
    public ChatResponder Responder { get; set; }

    /// <summary>The transcript, oldest first (tracked). Set it to load or reset history while idle.</summary>
    public Signal<IReadOnlyList<ChatMessage>> Messages { get; }

    /// <summary>A reply is being written (tracked). The prompt input shows Stop instead of Send.</summary>
    public IReadOnlySignal<bool> Busy => _busy;

    /// <summary>
    /// Raised when a reply ends, however it ended (done, stopped or failed). A handler that throws is
    /// written to <see cref="Console.Error"/>; the other handlers still run.
    /// </summary>
    public event Action<ChatMessage>? ReplyEnded;

    /// <summary>Raised after <see cref="ReplyEnded"/> with the reply's finished <see cref="ChatRun"/>: log it, bill it, show it.</summary>
    public event Action<ChatMessage, ChatRun>? RunEnded;

    // The time the run record uses; tests replace it.
    internal Func<DateTimeOffset> Clock { get; set; } = () => DateTimeOffset.UtcNow;

    /// <summary>Sends text as the person's message and streams the reply. Ignored while a reply is being written, and when empty.</summary>
    public Task SendAsync(string text) => SendAsync(new ChatPrompt(text));

    /// <summary>Sends a prompt (text and files) and streams the reply. Ignored while a reply is being written, and when empty.</summary>
    public Task SendAsync(ChatPrompt prompt)
    {
        if (_busy.Peek() || (string.IsNullOrWhiteSpace(prompt.Text) && prompt.Attachments.Count == 0))
        {
            return Task.CompletedTask;
        }

        Append(new ChatMessage(ChatRole.User, prompt.Text.Trim(), prompt.Attachments));
        return ReplyAsync();
    }

    /// <summary>Adds a message without asking the model: a system instruction, or a note of your own.</summary>
    public ChatMessage Add(ChatRole role, string text)
    {
        var message = new ChatMessage(role, text);
        Append(message);
        return message;
    }

    /// <summary>
    /// Stops the reply being written. What arrived stays, marked <see cref="ChatMessageState.Stopped"/>;
    /// running tool calls and run steps end as <see cref="ToolCallStatus.Cancelled"/> and
    /// <see cref="ChatRunStepStatus.Cancelled"/> at this moment, a waiting approval is cancelled, and
    /// the run's <see cref="ChatRun.Outcome"/> is <see cref="ChatRunOutcome.Stopped"/>.
    /// </summary>
    public void Stop()
    {
        if (_reply is not { } reply)
        {
            return;
        }

        _run?.Cancel();
        End(reply, ChatMessageState.Stopped, null);
    }

    /// <summary>
    /// Approves a waiting <see cref="ApprovalPart"/> of the reply being written: the responder's
    /// <see cref="ChatRequest.WaitForApprovalAsync"/> returns true. False when there is no such approval waiting.
    /// </summary>
    public bool Approve(string approvalId) => Answer(approvalId, true);

    /// <summary>Rejects a waiting approval: <see cref="ChatRequest.WaitForApprovalAsync"/> returns false. False when there is no such approval waiting.</summary>
    public bool Reject(string approvalId) => Answer(approvalId, false);

    /// <summary>Writes the last reply again: drops it and runs the responder on the conversation before it.</summary>
    public Task RetryAsync()
    {
        var messages = Messages.Peek();
        if (_busy.Peek() || messages.Count == 0)
        {
            return Task.CompletedTask;
        }

        if (messages[messages.Count - 1].Role == ChatRole.Assistant)
        {
            Messages.Value = messages.Take(messages.Count - 1).ToArray();
        }

        return Messages.Peek().Any(m => m.Role == ChatRole.User) ? ReplyAsync() : Task.CompletedTask;
    }

    /// <summary>Empties the transcript, stopping any reply first.</summary>
    public void Clear()
    {
        Stop();
        Messages.Value = Array.Empty<ChatMessage>();
    }

    private void Append(ChatMessage message) => Messages.Value = Messages.Peek().Append(message).ToArray();

    private async Task ReplyAsync()
    {
        var request = new ChatRequest(Messages.Peek());
        var reply = new ChatMessage(ChatRole.Assistant) { Run = new ChatRun(Clock()) };
        reply.State.Value = ChatMessageState.Pending;
        var run = new CancellationTokenSource();
        (_run, _reply, _request) = (run, reply, request);
        _busy.Value = true;
        Append(reply);

        try
        {
            var updates = Responder(request, run.Token).GetAsyncEnumerator(run.Token);
            try
            {
                while (true)
                {
                    // The text that arrived shows before the loop waits for more: chunks that came
                    // together are published as one.
                    var next = updates.MoveNextAsync();
                    if (!next.IsCompleted)
                    {
                        Publish(reply);
                    }

                    if (!await next || run.IsCancellationRequested)
                    {
                        break;
                    }

                    var update = updates.Current;
                    Scheduler.Batch(() => Apply(reply, update));
                }
            }
            finally
            {
                await updates.DisposeAsync();
            }

            End(reply, ChatMessageState.Done, null);
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
            End(reply, ChatMessageState.Stopped, null);
        }
        catch (Exception ex)
        {
            End(reply, ChatMessageState.Error, ex.Message);
        }
        finally
        {
            run.Dispose();
        }
    }

    private void Publish(ChatMessage reply)
    {
        if (ReferenceEquals(_reply, reply))
        {
            Scheduler.Batch(reply.PublishText);
        }
    }

    private void Apply(ChatMessage reply, ChatUpdate update)
    {
        if (!ReferenceEquals(_reply, reply))
        {
            return;
        }

        if (update.Thinking is { Length: > 0 } thinking)
        {
            reply.AppendReasoning(thinking);
        }

        if (update.Status is not null)
        {
            reply.Status.Value = update.Status.Length == 0 ? null : update.Status;
        }

        if (update.Text is { Length: > 0 } text)
        {
            reply.Run?.MarkFirstText(Clock());
            reply.AppendText(text);
            reply.State.Value = ChatMessageState.Streaming;
        }

        if (update.Event is { } e)
        {
            Apply(reply, e);
        }
    }

    private void Apply(ChatMessage reply, ChatEvent e)
    {
        var run = reply.Run;
        switch (e)
        {
            case ChatToolStarted started when reply.FindPart<ToolCallPart>(p => p.CallId == started.CallId) is null:
            {
                var now = Clock();
                reply.AddPart(new ToolCallPart(started.CallId, started.Name, started.Arguments, now, started.ParentId));
                run?.StartStep(started.CallId, started.ParentId, ChatRunStepKind.Tool, started.Name, started.Arguments, now);
                reply.State.Value = ChatMessageState.Streaming;
                break;
            }

            case ChatToolArgs args when reply.FindPart<ToolCallPart>(p => p.CallId == args.CallId) is { } tool:
                tool.Arguments.Value = tool.Arguments.Peek() + args.ArgumentsDelta;
                run?.FindStep(args.CallId)?.AppendInput(args.ArgumentsDelta);
                break;

            case ChatToolEnded ended when reply.FindPart<ToolCallPart>(p => p.CallId == ended.CallId) is { } tool
                && tool.Status.Peek() != ToolCallStatus.Skipped:
            {
                var now = Clock();
                tool.Result.Value = ended.Result;
                tool.EndedAt.Value = now;
                tool.Status.Value = ended.IsError ? ToolCallStatus.Error : ToolCallStatus.Done;
                run?.FindStep(ended.CallId)?.End(now, ended.IsError ? ChatRunStepStatus.Error : ChatRunStepStatus.Done, ended.Result);
                break;
            }

            case ChatToolSkipped skipped when reply.FindPart<ToolCallPart>(p => p.CallId == skipped.CallId) is { } tool:
                Skip(reply, tool, skipped.Reason, skipped.Reason);
                break;

            case ChatApprovalAsked asked when reply.FindPart<ApprovalPart>(p => p.ApprovalId == asked.ApprovalId) is null:
                reply.AddPart(new ApprovalPart(asked.ApprovalId, asked.Title, asked.Detail) { CallId = asked.CallId });
                _request?.Ask(asked.ApprovalId);
                run?.StartStep(asked.ApprovalId, null, ChatRunStepKind.Approval, asked.Title, asked.Detail, Clock());
                reply.State.Value = ChatMessageState.Streaming;
                break;

            case ChatViewShown view:
                reply.AddPart(new ViewPart(view.ViewKind, view.Spec, view.Title));
                reply.State.Value = ChatMessageState.Streaming;
                break;

            case ChatUsage usage:
                run?.AddUsage(usage);
                break;

            case ChatStepStarted step when run is not null && run.FindStep(step.Id) is null:
                run.StartStep(step.Id, step.ParentId, step.Kind, step.Name, step.Input, Clock());
                break;

            case ChatStepEnded step:
            {
                var status = step.IsError ? ChatRunStepStatus.Error : step.Blocked ? ChatRunStepStatus.Blocked : ChatRunStepStatus.Done;
                run?.FindStep(step.Id)?.End(Clock(), status, step.Output, step.InputTokens, step.OutputTokens);
                break;
            }
        }
    }

    private bool Answer(string approvalId, bool approved)
    {
        if (_reply is not { } reply || _request is not { } request
            || reply.FindPart<ApprovalPart>(p => p.ApprovalId == approvalId) is not { } part
            || part.State.Peek() != ApprovalState.Waiting)
        {
            return false;
        }

        Scheduler.Batch(() =>
        {
            var now = Clock();
            part.State.Value = approved ? ApprovalState.Approved : ApprovalState.Rejected;
            reply.Run?.FindStep(approvalId)?.End(now, approved ? ChatRunStepStatus.Done : ChatRunStepStatus.Rejected, approved ? "Approved" : "Rejected");
            if (!approved && part.CallId is { } callId && reply.FindPart<ToolCallPart>(p => p.CallId == callId) is { } tool)
            {
                Skip(reply, tool, null, "Rejected");
            }
        });
        request.Answer(approvalId, approved);
        return true;
    }

    // A tool call that will not run: Skipped, on the part and its step. A call that already ended stays as it is.
    private void Skip(ChatMessage reply, ToolCallPart tool, string? result, string? stepOutput)
    {
        if (tool.Status.Peek() != ToolCallStatus.Running)
        {
            return;
        }

        var now = Clock();
        tool.Result.Value = result;
        tool.EndedAt.Value = now;
        tool.Status.Value = ToolCallStatus.Skipped;
        reply.Run?.FindStep(tool.CallId)?.End(now, ChatRunStepStatus.Skipped, stepOutput);
    }

    // Ends the reply once: a Stop and the loop noticing the cancellation both land here.
    private void End(ChatMessage reply, ChatMessageState state, string? error)
    {
        if (!ReferenceEquals(_reply, reply))
        {
            return;
        }

        var request = _request;
        (_run, _reply, _request) = (null, null, null);
        var now = Clock();
        Scheduler.Batch(() =>
        {
            reply.EndText();

            // A tool still waiting on an approval nobody answered never ran (unless the person stopped it).
            if (state != ChatMessageState.Stopped)
            {
                foreach (var part in reply.Parts.Peek())
                {
                    if (part is ApprovalPart { CallId: { } callId } gate && gate.State.Peek() == ApprovalState.Waiting
                        && reply.FindPart<ToolCallPart>(p => p.CallId == callId) is { } gated)
                    {
                        Skip(reply, gated, null, "Cancelled");
                    }
                }
            }

            foreach (var part in reply.Parts.Peek())
            {
                switch (part)
                {
                    case ToolCallPart tool when tool.Status.Peek() == ToolCallStatus.Running:
                        tool.EndedAt.Value = now;
                        tool.Status.Value = state switch
                        {
                            ChatMessageState.Done => ToolCallStatus.Done,
                            ChatMessageState.Stopped => ToolCallStatus.Cancelled,
                            _ => ToolCallStatus.Error,
                        };
                        break;
                    case ApprovalPart approval when approval.State.Peek() == ApprovalState.Waiting:
                        approval.State.Value = ApprovalState.Cancelled;
                        reply.Run?.FindStep(approval.ApprovalId)?.End(now, ChatRunStepStatus.Cancelled, "Cancelled");
                        break;
                }
            }

            reply.Run?.End(now, error, state switch
            {
                ChatMessageState.Stopped => ChatRunOutcome.Stopped,
                ChatMessageState.Error => ChatRunOutcome.Error,
                _ => ChatRunOutcome.Done,
            });
            reply.Status.Value = null;
            reply.Error.Value = error;
            reply.State.Value = state;
            _busy.Value = false;
        });

        request?.End();

        // The app's handlers run after the reply's state is final. Each runs on its own: one that
        // throws neither stops the others nor reaches the session (which would end the reply a second
        // time, or throw out of Stop); its exception is written to Console.Error, as BzVirtualizer and BzDataTable do with a failed provider.
        Raise(ReplyEnded, h => h(reply));
        if (reply.Run is { } run)
        {
            Raise(RunEnded, h => h(reply, run));
        }
    }

    private void Raise<T>(T? handlers, Action<T> invoke)
        where T : Delegate
    {
        if (handlers is null)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                invoke((T)handler);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ChatSession: a ReplyEnded or RunEnded handler failed. " + ex);
            }
        }
    }
}
