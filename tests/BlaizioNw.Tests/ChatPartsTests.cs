using System.Runtime.CompilerServices;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

// The reply as parts (text, reasoning, tools, approvals, views), the run record and pricing.
public class ChatPartsTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // A clock the test moves by hand.
    private sealed class Clock
    {
        public DateTimeOffset Now { get; set; } = T0;

        public void Advance(double seconds) => Now = Now.AddSeconds(seconds);
    }

    private static (ChatSession session, Clock clock) Session(ChatResponder responder)
    {
        var clock = new Clock();
        var session = new ChatSession(responder) { Clock = () => clock.Now };
        return (session, clock);
    }

    [Fact]
    public async Task Parts_keep_arrival_order_and_Text_joins_the_text_parts()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return new ChatUpdate(Thinking: "Plan. ");
            yield return new ChatUpdate(Thinking: "Search.");
            yield return "Let me ";
            yield return "look. ";
            await Task.Yield();
            yield return ChatUpdate.ToolStarted("c1", "search", "{\"q\":");
            yield return ChatUpdate.ToolArgs("c1", "\"x\"}");
            yield return ChatUpdate.ToolEnded("c1", "3 hits");
            yield return new ChatUpdate(Thinking: "Good.");
            yield return "Found ";
            yield return "three.";
            yield return ChatUpdate.View("chart", 42, "Hits");
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("go");
        var reply = session.Messages.Peek()[1];
        var parts = reply.Parts.Peek();

        Assert.Equal(
            [ChatPartKind.Reasoning, ChatPartKind.Text, ChatPartKind.ToolCall, ChatPartKind.Reasoning, ChatPartKind.Text, ChatPartKind.View],
            parts.Select(p => p.Kind));
        Assert.Equal("Plan. Search.", ((ReasoningPart)parts[0]).Text.Peek());
        Assert.Equal("Let me look. ", ((TextPart)parts[1]).Text.Peek());
        Assert.Equal("Found three.", ((TextPart)parts[4]).Text.Peek());
        Assert.Equal("Let me look. Found three.", reply.Content);
        Assert.Equal("Plan. Search.Good.", reply.Thinking.Peek());
        var view = Assert.IsType<ViewPart>(parts[5]);
        Assert.Equal(("chart", (object)42, "Hits"), (view.ViewKind, view.Spec, view.Title));
        Assert.Equal(parts.Count, parts.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public async Task A_plain_text_reply_is_one_text_part()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return "Hello ";
            yield return "there";
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("hi");
        var reply = session.Messages.Peek()[1];
        var part = Assert.IsType<TextPart>(Assert.Single(reply.Parts.Peek()));
        Assert.Equal("Hello there", part.Text.Peek());
        Assert.Equal("Hello there", reply.Content);

        var loaded = new ChatMessage(ChatRole.Assistant, "From history");
        Assert.Equal("From history", Assert.IsType<TextPart>(Assert.Single(loaded.Parts.Peek())).Text.Peek());
        Assert.Empty(new ChatMessage(ChatRole.Assistant).Parts.Peek());
        Assert.Null(loaded.Run);
    }

    [Fact]
    public async Task A_tool_call_runs_then_ends_with_its_result_and_a_timed_step()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return ChatUpdate.ToolStarted("c1", "get_weather", "{\"city\":\"Oslo\"}");
            await release.Task;
            yield return ChatUpdate.ToolEnded("c1", "4 °C");
            yield return ChatUpdate.ToolStarted("c2", "send", "{}");
            yield return ChatUpdate.ToolEnded("c2", "Mailbox full", isError: true);
        }

        var (session, clock) = Session(Respond);
        var sending = session.SendAsync("weather?");
        var reply = session.Messages.Peek()[1];
        var tool = Assert.IsType<ToolCallPart>(Assert.Single(reply.Parts.Peek()));
        Assert.Equal(ChatMessageState.Streaming, reply.State.Peek());
        Assert.Equal(ToolCallStatus.Running, tool.Status.Peek());
        Assert.Equal(("c1", "get_weather", "{\"city\":\"Oslo\"}"), (tool.CallId, tool.Name, tool.Arguments.Peek()));
        Assert.Null(tool.Duration);

        clock.Advance(1.5);
        release.SetResult();
        await sending;

        Assert.Equal(ToolCallStatus.Done, tool.Status.Peek());
        Assert.Equal("4 °C", tool.Result.Peek());
        Assert.Equal(TimeSpan.FromSeconds(1.5), tool.Duration);
        var failed = Assert.IsType<ToolCallPart>(reply.Parts.Peek()[1]);
        Assert.Equal(ToolCallStatus.Error, failed.Status.Peek());
        Assert.Equal("Mailbox full", failed.Result.Peek());

        var steps = reply.Run!.Steps;
        Assert.Equal(2, steps.Count);
        Assert.Equal((ChatRunStepKind.Tool, "get_weather", ChatRunStepStatus.Done, "4 °C"), (steps[0].Kind, steps[0].Name, steps[0].Status, steps[0].Output));
        Assert.Equal(TimeSpan.FromSeconds(1.5), steps[0].Duration);
        Assert.Equal(ChatRunStepStatus.Error, steps[1].Status);
        Assert.Equal(2, reply.Run.ToolCount);
    }

    [Fact]
    public async Task Stop_cancels_running_tools_and_steps_at_the_stop_time()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return ChatUpdate.StepStarted("plan", ChatRunStepKind.Model, "planner");
            yield return ChatUpdate.ToolStarted("c1", "slow", parentId: "plan");
            await Task.Delay(Timeout.Infinite, ct);
            yield return "never";
        }

        var (session, clock) = Session(Respond);
        var sending = session.SendAsync("go");
        var reply = session.Messages.Peek()[1];
        clock.Advance(2);
        session.Stop();
        clock.Advance(5);
        await sending;

        var tool = Assert.IsType<ToolCallPart>(Assert.Single(reply.Parts.Peek()));
        Assert.Equal(ToolCallStatus.Cancelled, tool.Status.Peek());
        Assert.Equal(TimeSpan.FromSeconds(2), tool.Duration);
        Assert.Equal(ChatMessageState.Stopped, reply.State.Peek());

        var run = reply.Run!;
        Assert.Equal(ChatRunOutcome.Stopped, run.Outcome);
        Assert.True(run.Stopped);
        Assert.Null(run.Error);
        Assert.Equal(TimeSpan.FromSeconds(2), run.Duration);
        Assert.All(run.Steps, s => Assert.Equal((ChatRunStepStatus.Cancelled, TimeSpan.FromSeconds(2)), (s.Status, s.Duration)));
    }

    [Fact]
    public async Task Run_outcome_is_running_then_done_or_error()
    {
        var gate = new TaskCompletionSource();
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return ChatUpdate.ToolStarted("c1", "never_ended");
            await gate.Task;
            if (request.Prompt?.Content == "fail")
            {
                throw new InvalidOperationException("boom");
            }
        }

        var (session, _) = Session(Respond);
        var sending = session.SendAsync("ok");
        var reply = session.Messages.Peek()[1];
        Assert.Equal(ChatRunOutcome.Running, reply.Run!.Outcome);
        gate.SetResult();
        await sending;
        Assert.Equal(ChatRunOutcome.Done, reply.Run.Outcome);
        Assert.False(reply.Run.Stopped);
        Assert.Equal(ToolCallStatus.Done, ((ToolCallPart)reply.Parts.Peek()[0]).Status.Peek());

        await session.SendAsync("fail");
        var failed = session.Messages.Peek()[3];
        Assert.Equal(ChatRunOutcome.Error, failed.Run!.Outcome);
        Assert.Equal(ToolCallStatus.Error, ((ToolCallPart)failed.Parts.Peek()[0]).Status.Peek());
        Assert.Equal(ChatRunStepStatus.Error, Assert.Single(failed.Run.Steps).Status);
    }

    // Asks for approval, waits for the answer, then says what happened.
    private static async IAsyncEnumerable<ChatUpdate> Asks(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return ChatUpdate.ApprovalAsked("a1", "Send the email?", "To: team@example.com");
        var approved = await request.WaitForApprovalAsync("a1", ct);
        yield return approved ? "Sent." : "Not sent.";
    }

    [Theory]
    [InlineData(true, ApprovalState.Approved, "Sent.")]
    [InlineData(false, ApprovalState.Rejected, "Not sent.")]
    public async Task An_approval_waits_for_the_answer(bool approve, ApprovalState state, string text)
    {
        var (session, _) = Session(Asks);
        var sending = session.SendAsync("email the team");
        var reply = session.Messages.Peek()[1];
        var part = Assert.IsType<ApprovalPart>(Assert.Single(reply.Parts.Peek()));
        Assert.Equal(("Send the email?", "To: team@example.com", ApprovalState.Waiting), (part.Title, part.Detail, part.State.Peek()));
        Assert.True(session.Busy.Value);
        Assert.False(session.Approve("other"));

        Assert.True(approve ? session.Approve("a1") : session.Reject("a1"));
        Assert.False(session.Approve("a1"));   // answered once
        await sending;

        Assert.Equal(state, part.State.Peek());
        Assert.Equal(text, reply.Content);
        Assert.Equal(ChatMessageState.Done, reply.State.Peek());
        var step = Assert.Single(reply.Run!.Steps);
        Assert.Equal((ChatRunStepKind.Approval, approve ? ChatRunStepStatus.Done : ChatRunStepStatus.Rejected, approve ? "Approved" : "Rejected"), (step.Kind, step.Status, step.Output));
    }

    // Announces a tool, asks before running it (the approval names the call), runs it only when approved.
    private static async IAsyncEnumerable<ChatUpdate> Gated(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return ChatUpdate.ToolStarted("c1", "send_email", "{}");
        yield return ChatUpdate.ApprovalAsked("a1", "Send the email?", null, callId: "c1");
        if (await request.WaitForApprovalAsync("a1", ct))
        {
            yield return ChatUpdate.ToolEnded("c1", "Sent.");
        }

        yield return "Finished.";
    }

    [Theory]
    [InlineData(true, ToolCallStatus.Done, ChatRunStepStatus.Done)]
    [InlineData(false, ToolCallStatus.Skipped, ChatRunStepStatus.Skipped)]
    public async Task Rejecting_an_approval_skips_the_tool_it_gates(bool approve, ToolCallStatus status, ChatRunStepStatus stepStatus)
    {
        var (session, clock) = Session(Gated);
        var sending = session.SendAsync("email it");
        var reply = session.Messages.Peek()[1];
        var approval = Assert.IsType<ApprovalPart>(reply.Parts.Peek()[1]);
        Assert.Equal("c1", approval.CallId);

        clock.Advance(3);
        Assert.True(approve ? session.Approve("a1") : session.Reject("a1"));
        await sending;

        var tool = Assert.IsType<ToolCallPart>(reply.Parts.Peek()[0]);
        Assert.Equal(status, tool.Status.Peek());
        Assert.Equal(TimeSpan.FromSeconds(3), tool.Duration);
        Assert.Equal(approve ? "Sent." : null, tool.Result.Peek());
        var steps = reply.Run!.Steps;
        Assert.Equal((stepStatus, approve ? "Sent." : "Rejected"), (steps[0].Status, steps[0].Output));
        Assert.Equal(approve ? ChatRunStepStatus.Done : ChatRunStepStatus.Rejected, steps[1].Status);
        Assert.Equal(ChatRunOutcome.Done, reply.Run.Outcome);
    }

    [Fact]
    public async Task A_gated_tool_whose_approval_is_never_answered_is_skipped_or_cancelled_on_stop()
    {
        async IAsyncEnumerable<ChatUpdate> Leaves(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return ChatUpdate.ToolStarted("c1", "send_email");
            yield return ChatUpdate.ApprovalAsked("a1", "Send?", null, "c1");
        }

        var (session, _) = Session(Leaves);
        await session.SendAsync("go");
        var reply = session.Messages.Peek()[1];
        Assert.Equal(ToolCallStatus.Skipped, ((ToolCallPart)reply.Parts.Peek()[0]).Status.Peek());
        Assert.Equal(ApprovalState.Cancelled, ((ApprovalPart)reply.Parts.Peek()[1]).State.Peek());
        Assert.Equal([ChatRunStepStatus.Skipped, ChatRunStepStatus.Cancelled], reply.Run!.Steps.Select(s => s.Status));

        var (stopped, _) = Session(Gated);
        var sending = stopped.SendAsync("go");
        stopped.Stop();
        await sending;
        var cut = stopped.Messages.Peek()[1];
        Assert.Equal(ToolCallStatus.Cancelled, ((ToolCallPart)cut.Parts.Peek()[0]).Status.Peek());
        Assert.Equal([ChatRunStepStatus.Cancelled, ChatRunStepStatus.Cancelled], cut.Run!.Steps.Select(s => s.Status));
    }

    [Fact]
    public async Task ToolSkipped_ends_a_started_call_as_skipped_with_its_reason()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return ChatUpdate.ToolStarted("c1", "delete_files");
            yield return ChatUpdate.ToolSkipped("c1", "Not allowed in read-only mode");
            yield return ChatUpdate.ToolEnded("c1", "late");   // ignored: the call already ended
            yield return ChatUpdate.ToolSkipped("unknown");     // ignored: no such call
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("clean up");
        var reply = session.Messages.Peek()[1];
        var tool = Assert.IsType<ToolCallPart>(Assert.Single(reply.Parts.Peek()));
        Assert.Equal((ToolCallStatus.Skipped, "Not allowed in read-only mode"), (tool.Status.Peek(), tool.Result.Peek()));
        var step = Assert.Single(reply.Run!.Steps);
        Assert.Equal((ChatRunStepStatus.Skipped, "Not allowed in read-only mode"), (step.Status, step.Output));
    }

    [Fact]
    public async Task Stop_cancels_a_waiting_approval()
    {
        var (session, _) = Session(Asks);
        var sending = session.SendAsync("email the team");
        var reply = session.Messages.Peek()[1];
        var part = Assert.IsType<ApprovalPart>(Assert.Single(reply.Parts.Peek()));

        session.Stop();
        await sending;

        Assert.Equal(ApprovalState.Cancelled, part.State.Peek());
        Assert.Equal(ChatMessageState.Stopped, reply.State.Peek());
        Assert.False(session.Approve("a1"));
        Assert.Equal((ChatRunStepStatus.Cancelled, "Cancelled"), (reply.Run!.Steps[0].Status, reply.Run.Steps[0].Output));
        Assert.Equal("", reply.Content);
    }

    [Fact]
    public async Task A_responder_that_ends_without_waiting_cancels_its_approval()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return ChatUpdate.ApprovalAsked("a1", "Go on?");
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("hi");
        var part = Assert.IsType<ApprovalPart>(Assert.Single(session.Messages.Peek()[1].Parts.Peek()));
        Assert.Equal(ApprovalState.Cancelled, part.State.Peek());
    }

    [Fact]
    public async Task The_run_records_timings_usage_and_steps()
    {
        Clock? clock = null;
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            clock!.Advance(0.5);
            yield return ChatUpdate.StepStarted("plan", ChatRunStepKind.Model, "planner", input: "the prompt");
            yield return ChatUpdate.ToolStarted("c1", "search", parentId: "plan");
            clock.Advance(0.25);
            yield return ChatUpdate.ToolEnded("c1", "ok");
            yield return ChatUpdate.StepEnded("plan", "a plan", inputTokens: 100, outputTokens: 20);
            yield return ChatUpdate.Usage("model-a", inputTokens: 1000, outputTokens: 200);
            clock.Advance(0.25);
            yield return "Answer";
            yield return ChatUpdate.Usage("model-b", inputTokens: 500, outputTokens: 50, cachedInputTokens: 300);
            clock.Advance(1);
        }

        var session = new ChatSession(Respond);
        clock = new Clock();
        session.Clock = () => clock.Now;
        ChatRun? ended = null;
        ChatMessage? endedReply = null;
        session.RunEnded += (m, r) => (endedReply, ended) = (m, r);
        await session.SendAsync("hi");

        var reply = session.Messages.Peek()[1];
        var run = reply.Run!;
        Assert.Same(run, ended);
        Assert.Same(reply, endedReply);
        Assert.Equal("model-b", run.Model);
        Assert.Equal(1500, run.InputTokens);
        Assert.Equal(250, run.OutputTokens);
        Assert.Equal(300, run.CachedInputTokens);
        Assert.Equal(T0, run.StartedAt);
        Assert.Equal(TimeSpan.FromSeconds(1), run.TimeToFirstText);
        Assert.Equal(TimeSpan.FromSeconds(2), run.Duration);
        Assert.Null(run.Error);

        Assert.Equal(["plan", "c1"], run.Steps.Select(s => s.Id));
        var plan = run.Steps[0];
        Assert.Equal((ChatRunStepKind.Model, "planner", "the prompt", "a plan", 100L, 20L), (plan.Kind, plan.Name, plan.Input, plan.Output, plan.InputTokens, plan.OutputTokens));
        Assert.Equal("plan", run.Steps[1].ParentId);
        Assert.Equal(TimeSpan.FromSeconds(0.25), run.Steps[1].Duration);
        Assert.Equal(1, run.ToolCount);
    }

    [Fact]
    public async Task Guardrails_record_passed_blocked_and_crashed_apart()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return ChatUpdate.StepStarted("agent", ChatRunStepKind.Agent, "support");
            yield return ChatUpdate.GuardrailStarted("g1", "PII filter", input: "the prompt", parentId: "agent");
            yield return ChatUpdate.GuardrailEnded("g1", passed: true);
            yield return ChatUpdate.GuardrailStarted("g2", "Prompt-injection check");
            yield return ChatUpdate.GuardrailEnded("g2", passed: false, output: "Hidden instructions found");
            yield return ChatUpdate.GuardrailStarted("g3", "Toxicity");
            yield return ChatUpdate.StepEnded("g3", "classifier timed out", isError: true);
            yield return ChatUpdate.StepEnded("agent", "ok");
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("hi");
        var steps = session.Messages.Peek()[1].Run!.Steps;
        Assert.All(steps.Skip(1), s => Assert.Equal(ChatRunStepKind.Guardrail, s.Kind));
        Assert.Equal(("PII filter", "the prompt", "agent"), (steps[1].Name, steps[1].Input, steps[1].ParentId));
        Assert.Equal(
            [ChatRunStepStatus.Done, ChatRunStepStatus.Done, ChatRunStepStatus.Blocked, ChatRunStepStatus.Error],
            steps.Select(s => s.Status));
        Assert.Equal("Hidden instructions found", steps[2].Output);
    }

    [Fact]
    public void The_run_summary_shows_the_guardrails_with_a_shield()
    {
        var run = new ChatRun(T0);
        using var r = Render(new BzRunSummary { Run = run, OnOpen = () => { } });
        Assert.Empty(r.FindAll("[data-slot=run-summary-guardrails]"));

        var g1 = run.StartStep("g1", null, ChatRunStepKind.Guardrail, "PII", null, T0);
        Assert.Empty(r.FindAll("[data-slot=run-summary-guardrails]"));   // still running
        g1.End(T0.AddSeconds(1), ChatRunStepStatus.Done, null);
        var item = r.Find("[data-slot=run-summary-guardrails]");
        Assert.Equal(("passed", "Guardrails passed"), (item.GetAttribute("data-state"), item.Text));
        Assert.Single(r.FindAll("[data-slot=run-summary-guardrails] svg"));
        Assert.Contains("Guardrails passed", r.Find("[data-slot=run-summary]").GetAttribute("aria-label"));

        run.StartStep("g2", null, ChatRunStepKind.Guardrail, "Injection", null, T0).End(T0.AddSeconds(2), ChatRunStepStatus.Blocked, "no");
        item = r.Find("[data-slot=run-summary-guardrails]");
        Assert.Equal(("blocked", "Guardrails blocked"), (item.GetAttribute("data-state"), item.Text));
    }

    [Fact]
    public async Task A_failed_run_keeps_its_error_and_a_user_message_has_no_run()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return ChatUpdate.StepStarted("s", ChatRunStepKind.Agent, "researcher");
            await Task.Yield();
            throw new InvalidOperationException("Model unreachable");
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("hi");
        Assert.Null(session.Messages.Peek()[0].Run);
        var run = session.Messages.Peek()[1].Run!;
        Assert.Equal("Model unreachable", run.Error);
        Assert.NotNull(run.EndedAt);
        Assert.Null(run.TimeToFirstText);
        Assert.Equal(ChatRunStepStatus.Error, Assert.Single(run.Steps).Status);
    }

    [Fact]
    public async Task Pricing_costs_a_run_from_the_apps_table()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return ChatUpdate.Usage("Model-A", inputTokens: 2_000, outputTokens: 1_000, cachedInputTokens: 10_000);
            yield return "ok";
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("hi");
        var run = session.Messages.Peek()[1].Run!;

        var pricing = new ChatPricing().Add("model-a", inputPerMillion: 3m, outputPerMillion: 15m, cachedInputPerMillion: 0.3m);
        // 2k × $3 + 1k × $15 + 10k × $0.30, per million.
        Assert.Equal(0.024m, pricing.Cost(run));
        Assert.Equal("$0.024", pricing.Format(0.024m));
        Assert.Equal("$1.20", pricing.Format(1.2m));
        Assert.Equal("$0.0042", pricing.Format(0.0042m));
        Assert.Null(new ChatPricing().Cost(run));
        Assert.Null(new ChatPricing().Add("other", 1m, 1m).Cost(run));

        // Without a cached price, cached tokens cost the input price.
        Assert.Equal(0.051m, new ChatPricing().Add("model-a", 3m, 15m).Cost(run));
    }

    [Fact]
    public async Task A_run_with_no_usage_has_no_cost()
    {
        var (session, _) = Session((request, ct) => Text());
        await session.SendAsync("hi");
        Assert.Null(new ChatPricing().Add("m", 1m, 1m).Cost(session.Messages.Peek()[1].Run!));

        static async IAsyncEnumerable<ChatUpdate> Text()
        {
            await Task.Yield();
            yield return "ok";
        }
    }

    private static TestRenderer Render(Component c) => TestRenderer.Render(c, new Services().Add<IBzScripts>(new FakeScripts()));

    [Fact]
    public void A_tool_call_shows_its_name_and_status_and_opens_to_its_arguments_and_result()
    {
        var part = new ToolCallPart("c1", "search_docs", "{\"q\":\"signals\"}", T0);
        using var r = Render(new BzToolCall { Part = part });
        var root = r.Find("[data-slot=tool-call]");
        Assert.Equal("running", root.GetAttribute("data-status"));
        Assert.Equal("search_docs", r.Find("[data-slot=tool-call-name]").Text);
        Assert.Equal("Running", r.Find("[data-slot=tool-call-status]").Text);
        Assert.Equal("", r.Find("[data-slot=tool-call-duration]").Text);
        Assert.Empty(r.FindAll("[data-slot=tool-call-detail]"));

        r.Click(r.Find("[data-slot=tool-call-trigger]"));
        Assert.Equal("true", r.Find("[data-slot=tool-call-trigger]").GetAttribute("aria-expanded"));
        Assert.Contains("signals", r.Find("[data-slot=tool-call-arguments] [data-slot=code-block-content]").Text);
        Assert.Equal("Waiting for the result", r.Find("[data-slot=tool-call-result]").Text.Replace("Result", ""));

        part.Result.Value = "3 pages";
        part.EndedAt.Value = T0.AddMilliseconds(1250);
        part.Status.Value = ToolCallStatus.Done;
        Assert.Equal("done", root.GetAttribute("data-status"));
        Assert.Equal("Done", r.Find("[data-slot=tool-call-status]").Text);
        Assert.Equal("1.3 s", r.Find("[data-slot=tool-call-duration]").Text);
        Assert.Contains("3 pages", r.Find("[data-slot=tool-call-result] [data-slot=code-block-content]").Text);

        part.Status.Value = ToolCallStatus.Error;
        Assert.Equal("error", root.GetAttribute("data-status"));
        Assert.Equal("Failed", r.Find("[data-slot=tool-call-status]").Text);
    }

    [Fact]
    public async Task A_stopped_reply_shows_its_tool_as_stopped_and_the_summary_says_so()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return ChatUpdate.ToolStarted("c1", "slow_lookup", "{}");
            await Task.Delay(Timeout.Infinite, ct);
            yield return "never";
        }

        var (session, clock) = Session(Respond);
        using var r = Render(new BzChat { Session = session, UsageDetail = ChatUsageDetail.Summary });
        var sending = session.SendAsync("go");
        clock.Advance(1.5);
        session.Stop();
        await sending;

        var tool = r.Find("[data-role=assistant] [data-slot=tool-call]");
        Assert.Equal("cancelled", tool.GetAttribute("data-status"));
        Assert.Equal("Stopped", r.Find("[data-slot=tool-call-status]").Text);
        Assert.Equal("1.5 s", r.Find("[data-slot=tool-call-duration]").Text);
        r.Click(r.Find("[data-slot=tool-call-trigger]"));
        Assert.Contains("Stopped before it returned", r.Find("[data-slot=tool-call-result]").Text);

        Assert.Equal("Stopped", r.Find("[data-slot=run-summary-stopped]").Text);
        Assert.Empty(r.FindAll("[data-slot=chat-stopped]"));   // the summary says it once
    }

    [Fact]
    public async Task Labels_put_the_chat_in_another_language()
    {
        var de = new ChatLabels
        {
            ToolAwaitingApproval = "Wartet auf Freigabe",
            ToolSkipped = "Übersprungen",
            ToolSkippedResult = "Nicht ausgeführt",
            Reject = "Ablehnen",
            Rejected = "Abgelehnt",
            Send = "Senden",
        };
        var (session, _) = Session(Gated);
        using var r = Render(new BzChat { Session = session, Labels = de });
        var sending = session.SendAsync("email it");
        Assert.Equal("Wartet auf Freigabe", r.Find("[data-slot=tool-call-status]").Text);
        Assert.Contains("Ablehnen", r.Find("[data-slot=approval-reject]").Text);
        r.Click(r.Find("[data-slot=approval-reject]"));
        await sending;

        Assert.Contains("Abgelehnt", r.Find("[data-role=assistant] [data-slot=approval]").Text);
        Assert.Equal("Übersprungen", r.Find("[data-slot=tool-call-status]").Text);
        r.Click(r.Find("[data-slot=tool-call-trigger]"));
        Assert.Contains("Nicht ausgeführt", r.Find("[data-slot=tool-call-result]").Text);
        Assert.NotNull(r.FindAll("[aria-label=Senden]").FirstOrDefault());
    }

    [Fact]
    public async Task Rejecting_in_the_panel_shows_the_gated_tool_as_skipped()
    {
        var (session, _) = Session(Gated);
        using var r = Render(new BzChat { Session = session });
        var sending = session.SendAsync("email it");
        Assert.Equal("awaiting-approval", r.Find("[data-role=assistant] [data-slot=tool-call]").GetAttribute("data-status"));
        Assert.Equal("Awaiting approval", r.Find("[data-slot=tool-call-status]").Text);
        r.Click(r.Find("[data-slot=approval-reject]"));
        await sending;

        Assert.Equal("rejected", r.Find("[data-role=assistant] [data-slot=approval]").GetAttribute("data-state"));
        Assert.Contains("Rejected", r.Find("[data-role=assistant] [data-slot=approval]").Text);
        Assert.Equal("skipped", r.Find("[data-role=assistant] [data-slot=tool-call]").GetAttribute("data-status"));
        Assert.Equal("Skipped", r.Find("[data-slot=tool-call-status]").Text);
        r.Click(r.Find("[data-slot=tool-call-trigger]"));
        Assert.Contains("Not run", r.Find("[data-slot=tool-call-result]").Text);
    }

    [Fact]
    public async Task The_panel_draws_a_reply_with_tools_part_by_part()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return new ChatUpdate(Thinking: "Need data.");
            yield return "Checking. ";
            yield return ChatUpdate.ToolStarted("c1", "lookup", "{}");
            await release.Task;
            yield return ChatUpdate.ToolEnded("c1", "42");
            yield return "The answer is 42.";
        }

        var (session, _) = Session(Respond);
        using var r = Render(new BzChat { Session = session });
        var sending = session.SendAsync("question");

        Assert.Single(r.FindAll("[data-role=assistant] [data-slot=reasoning]"));
        Assert.Equal("Checking. ", r.Find("[data-role=assistant] [data-slot=streaming-text]").Text);
        Assert.Equal("running", r.Find("[data-role=assistant] [data-slot=tool-call]").GetAttribute("data-status"));

        release.SetResult();
        await sending;
        var texts = r.FindAll("[data-role=assistant] [data-slot=streaming-text]");
        Assert.Equal(["Checking. ", "The answer is 42."], texts.Select(t => t.Text));
        Assert.Equal("done", r.Find("[data-role=assistant] [data-slot=tool-call]").GetAttribute("data-status"));
        Assert.Equal("done", r.Find("[data-role=assistant]").GetAttribute("data-state"));
        Assert.Single(r.FindAll("[data-role=assistant] [aria-label=\"Copy reply\"]"));
    }

    [Fact]
    public async Task ReplyContent_gets_each_text_part_on_its_own()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return "One.";
            yield return ChatUpdate.ToolStarted("c1", "t");
            yield return ChatUpdate.ToolEnded("c1", "ok");
            yield return "Two.";
        }

        var (session, _) = Session(Respond);
        var seen = new List<ChatMessage>();
        using var r = Render(new BzChat
        {
            Session = session,
            ReplyContent = new Slot<ChatMessage>(m =>
            {
                seen.Add(m);
                return Html.Div(Html.Attr("data-test", "md"), Html.Text(() => m.Text.Value));
            }),
        });
        await session.SendAsync("go");
        Assert.Equal(["One.", "Two."], r.FindAll("[data-test=md]").Select(e => e.Text));
        var reply = session.Messages.Peek()[1];
        Assert.All(seen, m => Assert.Equal(reply.Id, m.Id));
        Assert.Equal("One.Two.", reply.Content);
    }

    [Fact]
    public void An_approval_card_answers_then_shows_the_outcome()
    {
        var part = new ApprovalPart("a1", "Delete 3 files?", "report.pdf, a.txt, b.txt");
        var answers = new List<bool>();
        using (var r = Render(new BzApproval { Part = part, OnAnswer = answers.Add }))
        {
            Assert.Equal("waiting", r.Find("[data-slot=approval]").GetAttribute("data-state"));
            Assert.Equal("Delete 3 files?", r.Find("[data-slot=approval-title]").Text);
            Assert.Equal("report.pdf, a.txt, b.txt", r.Find("[data-slot=approval-detail]").Text);
            r.Click(r.Find("[data-slot=approval-reject]"));
            Assert.Equal([false], answers);

            part.State.Value = ApprovalState.Rejected;
            Assert.Empty(r.FindAll("[data-slot=approval-approve]"));
            Assert.Equal("rejected", r.Find("[data-slot=approval]").GetAttribute("data-state"));
            Assert.Contains("Rejected", r.Find("[data-slot=approval]").Text);
        }

        // Standalone, the buttons set the part's state.
        var own = new ApprovalPart("a2", "Go on?");
        using var s = Render(new BzApproval { Part = own });
        Assert.Empty(s.FindAll("[data-slot=approval-detail]"));
        s.Click(s.Find("[data-slot=approval-approve]"));
        Assert.Equal(ApprovalState.Approved, own.State.Peek());
        Assert.Equal("approved", s.Find("[data-slot=approval]").GetAttribute("data-state"));
    }

    [Fact]
    public async Task Approve_in_the_panel_lets_the_responder_go_on()
    {
        var (session, _) = Session(Asks);
        using var r = Render(new BzChat { Session = session });
        var sending = session.SendAsync("email the team");
        Assert.Equal("waiting", r.Find("[data-role=assistant] [data-slot=approval]").GetAttribute("data-state"));
        Assert.True(session.Busy.Value);

        r.Click(r.Find("[data-slot=approval-approve]"));
        await sending;
        Assert.Equal("approved", r.Find("[data-role=assistant] [data-slot=approval]").GetAttribute("data-state"));
        Assert.Equal("Sent.", r.Find("[data-role=assistant] [data-slot=streaming-text]").Text);
        Assert.Equal("done", r.Find("[data-role=assistant]").GetAttribute("data-state"));
    }

    // One tool call, 1 834 + 166 cached tokens in, 320 out, 2.4 s, on "model-a".
    private static async IAsyncEnumerable<ChatUpdate> Metered(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        await Task.Yield();
        yield return ChatUpdate.ToolStarted("c1", "search");
        yield return ChatUpdate.ToolEnded("c1", "ok");
        yield return "Done.";
        yield return ChatUpdate.Usage("model-a", inputTokens: 1834, outputTokens: 320, cachedInputTokens: 166);
    }

    private static ChatSession MeteredSession()
    {
        // Each read of the clock moves it on 0.4 s: start, tool start, tool end, first text, end = 1.6 s.
        var clock = new Clock();
        return new ChatSession(Metered) { Clock = () => { var now = clock.Now; clock.Advance(0.4); return now; } };
    }

    [Fact]
    public async Task The_run_summary_is_off_by_default_and_a_quiet_line_in_Summary()
    {
        var session = MeteredSession();
        using (var r = Render(new BzChat { Session = session }))
        {
            await session.SendAsync("go");
            Assert.Empty(r.FindAll("[data-slot=run-summary]"));
        }

        var pricing = new ChatPricing().Add("model-a", 3m, 15m);
        using (var r = Render(new BzChat { Session = session, UsageDetail = ChatUsageDetail.Summary, Pricing = pricing, OnRunOpen = _ => throw new InvalidOperationException() }))
        {
            var summary = r.Find("[data-role=assistant] [data-slot=run-summary]");
            Assert.Equal("div", summary.Tag.ToLowerInvariant());
            Assert.Equal("2k in · 320 out", r.Find("[data-slot=run-summary-tokens]").Text);
            Assert.Equal("1.6 s", r.Find("[data-slot=run-summary-duration]").Text);
            Assert.Equal("1 tool", r.Find("[data-slot=run-summary-tools]").Text);
            Assert.Equal("$0.0108", r.Find("[data-slot=run-summary-cost]").Text);
            Assert.Empty(r.FindAll("[data-slot=run-summary-model]"));
            Assert.Contains("model-a", summary.GetAttribute("title"));
        }
    }

    [Fact]
    public async Task In_Full_the_summary_names_the_model_and_opens_the_run()
    {
        var session = MeteredSession();
        ChatMessage? opened = null;
        using var r = Render(new BzChat { Session = session, UsageDetail = ChatUsageDetail.Full, OnRunOpen = m => opened = m });
        await session.SendAsync("go");
        var summary = r.Find("[data-role=assistant] [data-slot=run-summary]");
        Assert.Equal("button", summary.Tag.ToLowerInvariant());
        Assert.Equal("model-a", r.Find("[data-slot=run-summary-model]").Text);
        Assert.Empty(r.FindAll("[data-slot=run-summary-cost]"));
        r.Click(summary);
        Assert.Same(session.Messages.Peek()[1], opened);
    }

    private sealed record Stat(string Label, int Value);

    [Fact]
    public void The_view_registry_draws_registered_kinds_and_nothing_else()
    {
        var views = new ChatViews().Register<Stat>("stat", s => Html.Div(Html.Attr("data-test", "stat"), s.Label + ": " + s.Value));
        Assert.True(views.Has("stat"));
        Assert.False(views.Has("chart"));
        Assert.NotNull(views.TryRender(new ViewPart("stat", new Stat("Users", 3))));
        Assert.Null(views.TryRender(new ViewPart("chart", new Stat("Users", 3))));
        Assert.Null(views.TryRender(new ViewPart("stat", "not a stat")));

        views.Register<Stat>("broken", _ => throw new InvalidOperationException("boom"));
        Assert.Null(views.TryRender(new ViewPart("broken", new Stat("x", 1))));
    }

    [Fact]
    public void A_view_card_has_a_title_bar_and_a_fixed_body_and_falls_back_when_unknown()
    {
        var views = new ChatViews().Register<Stat>("stat", s => Html.Div(Html.Attr("data-test", "stat"), s.Label + ": " + s.Value));
        using (var r = Render(new BzChatView { Part = new ViewPart("stat", new Stat("Users", 3), "Active users"), Views = views }))
        {
            Assert.Equal("Active users", r.Find("[data-slot=chat-view-title]").Text);
            Assert.Equal("Users: 3", r.Find("[data-slot=chat-view-body] [data-test=stat]").Text);
            Assert.Contains("h-80", r.Find("[data-slot=chat-view-body]").GetAttribute("class"));
            Assert.Single(r.FindAll("[data-slot=chat-view-expand]"));
        }

        using (var r = Render(new BzChatView { Part = new ViewPart("stat", 12, "Wrong spec"), Views = views }))
        {
            Assert.Equal("false", r.Find("[data-slot=chat-view]").GetAttribute("data-available"));
            Assert.Equal("Wrong spec", r.Find("[data-slot=chat-view-title]").Text);
            Assert.Equal("This view is not available here", r.Find("[data-slot=chat-view-fallback]").Text);
            Assert.Empty(r.FindAll("[data-slot=chat-view-expand]"));
        }

        using (var r = Render(new BzChatView { Part = new ViewPart("map", new Stat("x", 1)) }))
        {
            Assert.Equal("map", r.Find("[data-slot=chat-view-title]").Text);
            Assert.Single(r.FindAll("[data-slot=chat-view-fallback]"));
        }
    }

    [Fact]
    public async Task The_panel_draws_views_from_its_registry()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return "Here:";
            yield return ChatUpdate.View("stat", new Stat("Orders", 7), "Orders");
            yield return ChatUpdate.View("unknown", new Stat("x", 1), "Mystery");
        }

        var (session, _) = Session(Respond);
        var views = new ChatViews().Register<Stat>("stat", s => Html.Div(Html.Attr("data-test", "stat"), s.Label + ": " + s.Value));
        using var r = Render(new BzChat { Session = session, Views = views });
        await session.SendAsync("show");
        Assert.Equal("Orders: 7", r.Find("[data-role=assistant] [data-test=stat]").Text);
        Assert.Single(r.FindAll("[data-role=assistant] [data-slot=chat-view-fallback]"));
        Assert.Equal(2, r.FindAll("[data-role=assistant] [data-slot=chat-view]").Count);
    }

    [Fact]
    public async Task A_handler_that_throws_neither_stops_the_others_nor_reaches_the_session()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return "Hi.";
            await Task.Yield();
        }

        var (session, _) = Session(Respond);
        var calls = new List<string>();
        session.ReplyEnded += _ => throw new InvalidOperationException("app bug 1");
        session.ReplyEnded += _ => calls.Add("reply");
        session.RunEnded += (_, _) => throw new InvalidOperationException("app bug 2");
        session.RunEnded += (_, _) => calls.Add("run");

        var error = Console.Error;
        var log = new StringWriter();
        Console.SetError(log);
        try
        {
            await session.SendAsync("hello");
        }
        finally
        {
            Console.SetError(error);
        }

        var reply = session.Messages.Peek()[1];
        Assert.Equal(["reply", "run"], calls);
        Assert.Equal(ChatMessageState.Done, reply.State.Peek());
        Assert.Null(reply.Error.Peek());
        Assert.Equal("Hi.", reply.Content);
        Assert.False(session.Busy.Peek());
        Assert.Contains("app bug 1", log.ToString());
        Assert.Contains("app bug 2", log.ToString());
    }

    [Fact]
    public async Task Stop_does_not_throw_when_a_handler_does()
    {
        var (session, _) = Session(Asks);
        session.ReplyEnded += _ => throw new InvalidOperationException("app bug");
        var error = Console.Error;
        Console.SetError(new StringWriter());
        try
        {
            var sending = session.SendAsync("email the team");
            session.Stop();
            await sending;
        }
        finally
        {
            Console.SetError(error);
        }

        Assert.Equal(ChatMessageState.Stopped, session.Messages.Peek()[1].State.Peek());
        Assert.False(session.Busy.Peek());
    }

    [Fact]
    public async Task Waiting_for_an_approval_that_was_never_asked_fails_at_once()
    {
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            yield return "Checking. ";
            await request.WaitForApprovalAsync("typo", ct);
            yield return "Never.";
        }

        var (session, _) = Session(Respond);
        var sending = session.SendAsync("go");
        Assert.Same(sending, await Task.WhenAny(sending, Task.Delay(TimeSpan.FromSeconds(5))));
        var reply = session.Messages.Peek()[1];
        Assert.Equal(ChatMessageState.Error, reply.State.Peek());
        Assert.Contains("typo", reply.Error.Peek());
        Assert.Equal("Checking. ", reply.Content);
    }

    [Fact]
    public async Task The_end_of_a_reply_cancels_every_approval_still_waiting()
    {
        ChatRequest? seen = null;
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            seen = request;
            yield return ChatUpdate.ApprovalAsked("a1", "First?");
            yield return ChatUpdate.ApprovalAsked("a2", "Second?");
            await Task.Yield();
            throw new InvalidOperationException("model down");
        }

        var (session, _) = Session(Respond);
        await session.SendAsync("go");

        // Waits started after the reply ended, with no token, would have hung before.
        var first = seen!.WaitForApprovalAsync("a1");
        var second = seen.WaitForApprovalAsync("a2");
        Assert.True(first.IsCanceled);
        Assert.True(second.IsCanceled);
        Assert.False(session.Approve("a1"));
    }

    [Fact]
    public async Task Streamed_text_is_built_without_copying_it_per_chunk()
    {
        const int Chunks = 2000;
        async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
        {
            for (var i = 0; i < Chunks; i++)
            {
                yield return "ab";
                if (i % 500 == 499)
                {
                    await Task.Yield();
                }
            }

            yield return new ChatUpdate(Thinking: "x");
            yield return new ChatUpdate(Thinking: "y");
            yield return ChatUpdate.ToolStarted("c1", "search", "{}");
            yield return "tail";
        }

        var (session, _) = Session(Respond);
        var texts = new List<string>();
        var sending = session.SendAsync("go");
        var reply = session.Messages.Peek()[1];
        using var watch = new Effect(() => texts.Add(reply.Text.Value));
        await sending;

        var all = string.Concat(Enumerable.Repeat("ab", Chunks));
        Assert.Equal(all + "tail", reply.Content);
        var parts = reply.Parts.Peek();
        Assert.Equal(all, ((TextPart)parts[0]).Text.Peek());
        Assert.Equal("xy", ((ReasoningPart)parts[1]).Text.Peek());
        Assert.Equal("xy", reply.Thinking.Peek());
        Assert.Equal("tail", ((TextPart)parts[3]).Text.Peek());

        // Chunks that arrived together were published together: far fewer strings than chunks.
        Assert.True(texts.Count < 20, $"Text changed {texts.Count} times");
    }
}
