using System.Runtime.CompilerServices;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

public class ChatTests
{
    private static async IAsyncEnumerable<ChatUpdate> Words(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return new ChatUpdate(Thinking: "Hmm. ", Status: "Looking");
        await Task.Yield();
        yield return "You said ";
        yield return request.Prompt!.Content;
    }

    private static async IAsyncEnumerable<ChatUpdate> Failing(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return "Half an ans";
        await Task.Yield();
        throw new InvalidOperationException("Model unreachable");
    }

    // Streams one word, then waits for the test to release it (or for Stop).
    private sealed class Gate
    {
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return "First ";
            await Release.Task.WaitAsync(ct);
            yield return "second";
        }
    }

    private static (TestRenderer r, FakeScripts scripts) Render(Component c)
    {
        var scripts = new FakeScripts();
        return (TestRenderer.Render(c, new Services().Add<IBzScripts>(scripts)), scripts);
    }

    [Fact]
    public async Task A_reply_streams_into_the_session()
    {
        var session = new ChatSession(Words);
        await session.SendAsync("  hello  ");

        var messages = session.Messages.Peek();
        Assert.Equal(2, messages.Count);
        Assert.Equal(ChatRole.User, messages[0].Role);
        Assert.Equal("hello", messages[0].Content);
        Assert.Equal("You said hello", messages[1].Content);
        Assert.Equal("Hmm. ", messages[1].Thinking.Peek());
        Assert.Equal(ChatMessageState.Done, messages[1].State.Peek());
        Assert.Null(messages[1].Status.Peek());
        Assert.False(session.Busy.Value);
    }

    [Fact]
    public async Task Empty_prompts_are_ignored()
    {
        var session = new ChatSession(Words);
        await session.SendAsync("   ");
        Assert.Empty(session.Messages.Peek());
    }

    [Fact]
    public async Task System_messages_reach_the_responder()
    {
        IReadOnlyList<ChatMessage>? seen = null;
        async IAsyncEnumerable<ChatUpdate> Spy(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            seen = request.Messages;
            await Task.Yield();
            yield return "ok";
        }

        var session = new ChatSession(Spy);
        session.Add(ChatRole.System, "Answer briefly.");
        await session.SendAsync("hi");
        Assert.Equal([ChatRole.System, ChatRole.User], seen!.Select(m => m.Role));
    }

    [Fact]
    public async Task A_failed_reply_keeps_its_error_and_Retry_runs_again()
    {
        var session = new ChatSession(Failing);
        ChatMessage? ended = null;
        session.ReplyEnded += m => ended = m;
        await session.SendAsync("hi");

        var reply = session.Messages.Peek()[1];
        Assert.Equal(ChatMessageState.Error, reply.State.Peek());
        Assert.Equal("Model unreachable", reply.Error.Peek());
        Assert.Same(reply, ended);
        Assert.False(session.Busy.Value);

        session.Responder = Words;
        await session.RetryAsync();
        var messages = session.Messages.Peek();
        Assert.Equal(2, messages.Count);
        Assert.Equal("You said hi", messages[1].Content);
        Assert.Equal(ChatMessageState.Done, messages[1].State.Peek());
    }

    [Fact]
    public async Task Stop_keeps_what_arrived_and_drops_the_rest()
    {
        var gate = new Gate();
        var session = new ChatSession(gate.Respond);
        var sending = session.SendAsync("go");

        Assert.True(session.Busy.Value);
        var reply = session.Messages.Peek()[1];
        Assert.Equal(ChatMessageState.Streaming, reply.State.Peek());

        session.Stop();
        Assert.Equal(ChatMessageState.Stopped, reply.State.Peek());
        Assert.False(session.Busy.Value);

        gate.Release.TrySetResult();
        await sending;
        Assert.Equal("First ", reply.Content);
        Assert.Equal(ChatMessageState.Stopped, reply.State.Peek());
    }

    [Fact]
    public async Task A_prompt_sent_while_busy_is_ignored()
    {
        var gate = new Gate();
        var session = new ChatSession(gate.Respond);
        var sending = session.SendAsync("one");
        await session.SendAsync("two");
        Assert.Equal(2, session.Messages.Peek().Count);
        gate.Release.TrySetResult();
        await sending;
        Assert.Equal("First second", session.Messages.Peek()[1].Content);
    }

    [Fact]
    public void Enter_sends_and_empties_the_prompt()
    {
        var sent = new List<ChatPrompt>();
        var (r, _) = Render(new BzPromptInput { OnSubmit = sent.Add });
        using (r)
        {
            var field = r.Find("textarea[data-slot=prompt-input-field]");
            Assert.Equal("enter", field.GetAttribute("data-bz-prevent-keys"));
            Assert.NotNull(r.Find("[data-slot=prompt-input-send]").GetAttribute("disabled"));

            r.Input(field, "line one");
            r.KeyDown(field, "Enter", EventModifiers.Shift);
            Assert.Empty(sent);

            Assert.Null(r.Find("[data-slot=prompt-input-send]").GetAttribute("disabled"));
            r.KeyDown(field, "Enter");
            Assert.Equal("line one", Assert.Single(sent).Text);
            Assert.Equal("", field.GetAttribute("value") ?? "");
            Assert.NotNull(r.Find("[data-slot=prompt-input-send]").GetAttribute("disabled"));
        }
    }

    [Fact]
    public void While_busy_Send_becomes_Stop()
    {
        var busy = new Signal<bool>(true);
        var stopped = 0;
        var sent = 0;
        var (r, _) = Render(new BzPromptInput
        {
            Busy = new Prop<bool>(() => busy.Value),
            OnStop = () => stopped++,
            OnSubmit = _ => sent++,
        });
        using (r)
        {
            Assert.Empty(r.FindAll("[data-slot=prompt-input-send]"));
            var field = r.Find("textarea[data-slot=prompt-input-field]");
            r.Input(field, "queued");
            r.KeyDown(field, "Enter");
            Assert.Equal(0, sent);

            r.Click(r.Find("[data-slot=prompt-input-stop]"));
            Assert.Equal(1, stopped);
            Assert.Equal("true", r.Find("[data-slot=prompt-input]").GetAttribute("data-busy"));

            busy.Value = false;
            Assert.Empty(r.FindAll("[data-slot=prompt-input-stop]"));
            Assert.Single(r.FindAll("[data-slot=prompt-input-send]"));
        }
    }

    [Fact]
    public void The_attach_button_is_a_file_input()
    {
        var (r, _) = Render(new BzPromptInput { Accept = "image/*" });
        using (r)
        {
            var input = r.Find("[data-slot=prompt-input-attach] input[type=file]");
            Assert.Equal("image/*", input.GetAttribute("accept"));
            Assert.Equal("Attach files", input.GetAttribute("aria-label"));
        }

        var (none, _) = Render(new BzPromptInput { AllowAttachments = false });
        using (none)
        {
            Assert.Empty(none.FindAll("[data-slot=prompt-input-attach]"));
        }
    }

    [Fact]
    public void Thinking_is_a_polite_status()
    {
        var label = new Signal<string>("Thinking");
        var (r, _) = Render(new BzThinking { Label = new Prop<string>(() => label.Value) });
        using (r)
        {
            var status = r.Find("[data-slot=thinking]");
            Assert.Equal("status", status.GetAttribute("role"));
            Assert.Equal("Thinking", r.Find("[data-slot=thinking-label]").Text);
            label.Value = "Searching";
            Assert.Equal("Searching", r.Find("[data-slot=thinking-label]").Text);
            Assert.Equal("true", r.Find("[data-slot=thinking-dots]").GetAttribute("aria-hidden"));
        }
    }

    [Fact]
    public void Streaming_text_shows_a_caret_until_it_ends()
    {
        var streaming = new Signal<bool>(true);
        var (r, _) = Render(new BzStreamingText { Text = "Partial", Streaming = new Prop<bool>(() => streaming.Value) });
        using (r)
        {
            var text = r.Find("[data-slot=streaming-text]");
            Assert.Equal("true", text.GetAttribute("aria-busy"));
            Assert.Single(r.FindAll("[data-slot=streaming-caret]"));
            streaming.Value = false;
            Assert.Null(text.GetAttribute("aria-busy"));
            Assert.Empty(r.FindAll("[data-slot=streaming-caret]"));
        }
    }

    [Fact]
    public void The_panel_welcomes_then_shows_the_conversation()
    {
        var gate = new Gate();
        var session = new ChatSession(gate.Respond);
        var (r, _) = Render(new BzChat { Session = session, Suggestions = ["Hello there"] });
        using (r)
        {
            Assert.Single(r.FindAll("[data-slot=chat-empty]"));
            r.Click(r.Find("[data-slot=chat-suggestions] button"));

            Assert.Empty(r.FindAll("[data-slot=chat-empty]"));
            Assert.Equal("log", r.Find("[data-slot=message-scroller-content]").GetAttribute("role"));
            Assert.Equal("Hello there", r.Find("[data-role=user] [data-slot=bubble-content]").Text);
            Assert.Equal("streaming", r.Find("[data-role=assistant]").GetAttribute("data-state"));
            Assert.Equal("First ", r.Find("[data-role=assistant] [data-slot=streaming-text]").Text);
            Assert.NotNull(r.Find("[data-slot=prompt-input-stop]"));

            r.Click(r.Find("[data-slot=prompt-input-stop]"));
            Assert.Equal("stopped", r.Find("[data-role=assistant]").GetAttribute("data-state"));
            Assert.Single(r.FindAll("[data-slot=chat-retry]"));
            Assert.Single(r.FindAll("[data-slot=prompt-input-send]"));

            session.Clear();
            Assert.Single(r.FindAll("[data-slot=chat-empty]"));
        }
    }

    [Fact]
    public void By_default_suggestions_leave_with_the_welcome_and_there_is_no_band_above_the_prompt()
    {
        var gate = new Gate();
        var session = new ChatSession(gate.Respond);
        var (r, _) = Render(new BzChat { Session = session, Suggestions = ["Hello there"] });
        using (r)
        {
            r.Click(r.Find("[data-slot=chat-suggestions] button"));
            Assert.Empty(r.FindAll("[data-slot=chat-suggestion-chips]"));
            Assert.Empty(r.FindAll("[data-slot=chat-above-prompt]"));
        }
    }

    [Fact]
    public async Task Kept_suggestions_become_chips_above_the_prompt_disabled_while_busy()
    {
        var gate = new Gate();
        var session = new ChatSession(gate.Respond);
        var (r, _) = Render(new BzChat
        {
            Session = session,
            Suggestions = ["Hello there", "Tell me more"],
            SuggestionsMode = ChatSuggestionsMode.Keep,
            AbovePrompt = new Slot(() => Html.Div(Html.Attr("data-test", "notice"), "Answers may be wrong")),
        });
        using (r)
        {
            Assert.Single(r.FindAll("[data-slot=chat-composer] [data-slot=chat-above-prompt] [data-test=notice]"));
            Assert.Empty(r.FindAll("[data-slot=chat-suggestion-chips]"));   // the welcome has its own

            var sending = session.SendAsync("Hello there");
            var chips = r.FindAll("[data-slot=chat-composer] [data-slot=chat-suggestion-chips] button");
            Assert.Equal(["Hello there", "Tell me more"], chips.Select(c => c.Text));
            Assert.All(chips, c => Assert.NotNull(c.GetAttribute("disabled")));
            Assert.Single(r.FindAll("[data-slot=chat-above-prompt]"));

            gate.Release.SetResult();
            await sending;
            chips = r.FindAll("[data-slot=chat-suggestion-chips] button");
            Assert.All(chips, c => Assert.Null(c.GetAttribute("disabled")));
            r.Click(chips[1]);
            Assert.Equal("Tell me more", session.Messages.Peek()[2].Content);
        }
    }

    [Fact]
    public async Task A_pending_reply_shows_thinking_and_an_error_shows_Retry()
    {
        var session = new ChatSession(Failing);
        var (r, _) = Render(new BzChat { Session = session });
        using (r)
        {
            await session.SendAsync("hi");
            Assert.Equal("error", r.Find("[data-role=assistant]").GetAttribute("data-state"));
            Assert.Equal("Model unreachable", r.Find("[data-slot=chat-error] [data-slot=bubble-content]").Text);
            Assert.Single(r.FindAll("[data-slot=chat-retry]"));
        }

        var gate = new Gate();
        async IAsyncEnumerable<ChatUpdate> Slow(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await gate.Release.Task.WaitAsync(ct);
            yield return "done";
        }

        var pending = new ChatSession(Slow);
        var (p, _) = Render(new BzChat { Session = pending, ThinkingLabel = "Working" });
        using (p)
        {
            _ = pending.SendAsync("hi");
            Assert.Equal("pending", p.Find("[data-role=assistant]").GetAttribute("data-state"));
            Assert.Equal("Working", p.Find("[data-role=assistant] [data-slot=thinking-label]").Text);
            pending.Stop();
        }
    }
}
