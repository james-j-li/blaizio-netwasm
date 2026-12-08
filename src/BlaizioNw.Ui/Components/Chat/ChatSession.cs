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
/// responder can <c>yield return "word ";</c>.
/// </summary>
public sealed record ChatUpdate(string? Text = null, string? Thinking = null, string? Status = null)
{
    public static implicit operator ChatUpdate(string text) => new(text);
}

/// <summary>What a <see cref="ChatResponder"/> answers: the conversation so far, oldest first, ending with the person's latest message.</summary>
public sealed class ChatRequest
{
    public ChatRequest(IReadOnlyList<ChatMessage> messages) => Messages = messages;

    /// <summary>Every message before the reply being written, system messages included.</summary>
    public IReadOnlyList<ChatMessage> Messages { get; }

    /// <summary>The person's latest message: the one being answered.</summary>
    public ChatMessage? Prompt => Messages.LastOrDefault(m => m.Role == ChatRole.User);
}

/// <summary>
/// Streams the reply to <paramref name="request"/>. Wire it to your model; stop early when
/// <paramref name="cancellationToken"/> is cancelled (the person pressed Stop). Throwing shows the
/// exception's message on the reply, with a Retry button. Never put a model key in browser code: call
/// your own server, which holds it.
/// </summary>
public delegate IAsyncEnumerable<ChatUpdate> ChatResponder(ChatRequest request, CancellationToken cancellationToken);

/// <summary>
/// One message in a <see cref="ChatSession"/>. Its text, reasoning and state are signals, so a reply
/// that streams in updates only its own bubble.
/// </summary>
public sealed class ChatMessage
{
    private static int _next;

    public ChatMessage(ChatRole role, string text = "", IReadOnlyList<ChatAttachment>? attachments = null, string? id = null)
    {
        Role = role;
        Id = id ?? "msg-" + Interlocked.Increment(ref _next).ToString(System.Globalization.CultureInfo.InvariantCulture);
        Text = new Signal<string>(text);
        Attachments = attachments ?? Array.Empty<ChatAttachment>();
        State = new Signal<ChatMessageState>(ChatMessageState.Done);
    }

    /// <summary>Unique in the session; the transcript keys rows and scroll targets on it.</summary>
    public string Id { get; }

    public ChatRole Role { get; }

    /// <summary>When the message was created.</summary>
    public DateTimeOffset CreatedAt { get; } = DateTimeOffset.Now;

    /// <summary>The message text (tracked). Grows while the reply streams.</summary>
    public Signal<string> Text { get; }

    /// <summary>The model's visible reasoning, if the responder sends any (tracked).</summary>
    public Signal<string> Thinking { get; } = new("");

    /// <summary>What the model is doing right now, shown beside the thinking indicator (tracked). Cleared when the reply ends.</summary>
    public Signal<string?> Status { get; } = new(null);

    /// <summary>Where the message is in its life (tracked).</summary>
    public Signal<ChatMessageState> State { get; }

    /// <summary>Why the reply failed, when <see cref="State"/> is <see cref="ChatMessageState.Error"/> (tracked).</summary>
    public Signal<string?> Error { get; } = new(null);

    /// <summary>Files sent with the message.</summary>
    public IReadOnlyList<ChatAttachment> Attachments { get; }

    /// <summary>The text as it stands, untracked: for a responder building the model's input.</summary>
    public string Content => Text.Peek();
}

/// <summary>
/// A conversation and its streaming reply: the model behind <see cref="BzChat"/>. Send a prompt and the
/// session appends the person's message and a pending reply, runs the <see cref="ChatResponder"/>, and
/// streams its updates into the reply. Stop cancels it; Retry runs it again. Usable without BzChat, to
/// drive your own transcript.
/// </summary>
public sealed class ChatSession
{
    private readonly Signal<bool> _busy = new(false);
    private CancellationTokenSource? _run;
    private ChatMessage? _reply;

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

    /// <summary>Raised when a reply ends, however it ended (done, stopped or failed).</summary>
    public event Action<ChatMessage>? ReplyEnded;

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

    /// <summary>Stops the reply being written. What arrived stays, marked <see cref="ChatMessageState.Stopped"/>.</summary>
    public void Stop()
    {
        if (_reply is not { } reply)
        {
            return;
        }

        _run?.Cancel();
        End(reply, ChatMessageState.Stopped, null);
    }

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
        var reply = new ChatMessage(ChatRole.Assistant);
        reply.State.Value = ChatMessageState.Pending;
        var run = new CancellationTokenSource();
        (_run, _reply) = (run, reply);
        _busy.Value = true;
        Append(reply);

        try
        {
            await foreach (var update in Responder(request, run.Token).WithCancellation(run.Token))
            {
                if (run.IsCancellationRequested)
                {
                    break;
                }

                Scheduler.Batch(() => Apply(reply, update));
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

    private static void Apply(ChatMessage reply, ChatUpdate update)
    {
        if (update.Thinking is { Length: > 0 } thinking)
        {
            reply.Thinking.Value = reply.Thinking.Peek() + thinking;
        }

        if (update.Status is not null)
        {
            reply.Status.Value = update.Status.Length == 0 ? null : update.Status;
        }

        if (update.Text is { Length: > 0 } text)
        {
            reply.Text.Value = reply.Text.Peek() + text;
            reply.State.Value = ChatMessageState.Streaming;
        }
    }

    // Ends the reply once: a Stop and the loop noticing the cancellation both land here.
    private void End(ChatMessage reply, ChatMessageState state, string? error)
    {
        if (!ReferenceEquals(_reply, reply))
        {
            return;
        }

        (_run, _reply) = (null, null);
        Scheduler.Batch(() =>
        {
            reply.Status.Value = null;
            reply.Error.Value = error;
            reply.State.Value = state;
            _busy.Value = false;
        });
        ReplyEnded?.Invoke(reply);
    }
}
