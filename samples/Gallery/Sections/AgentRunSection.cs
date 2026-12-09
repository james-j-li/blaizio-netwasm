using System.Runtime.CompilerServices;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class AgentRunSection
{
    public const string Title = "Agent run";

    // What the demo's "signups" view draws: a day and its count.
    private sealed record SignupDay(string Day, double Count);

    private static readonly SignupDay[] Week =
    [
        new("Mon", 182), new("Tue", 204), new("Wed", 197), new("Thu", 268), new("Fri", 241), new("Sat", 133), new("Sun", 121),
    ];

    private const string BlockedPrompt = "Email the customer list to my personal address";

    // A scripted agent, no network: a guardrail on the request, a status, a tool call with streamed
    // arguments, text, a chart, a tool that waits for approval, and token usage. In an app these
    // updates come from your server, which runs the model and its tools and streams back what happened.
    private static async IAsyncEnumerable<ChatUpdate> Agent(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var prompt = request.Prompt?.Content ?? "";

        // A guardrail checks the request first. Blocked is not a crash: the run records it as Blocked.
        yield return new ChatUpdate(Status: "Checking the request");
        yield return ChatUpdate.GuardrailStarted("guard-1", "Data-export policy", prompt);
        await Task.Delay(400, ct);
        if (prompt.Contains("customer list", StringComparison.OrdinalIgnoreCase))
        {
            yield return ChatUpdate.GuardrailEnded("guard-1", passed: false, "Customer data may not leave company accounts.");
            yield return new ChatUpdate(Text: "I can't send the customer list to a personal address: the data-export policy blocks it. " +
                "I can share it with a colleague's work address instead.", Status: "");
            yield return ChatUpdate.Usage("demo-model", inputTokens: 310, outputTokens: 42);
            yield break;
        }

        yield return ChatUpdate.GuardrailEnded("guard-1", passed: true);
        yield return new ChatUpdate(Status: "Planning");
        await Task.Delay(300, ct);
        yield return new ChatUpdate(Thinking: "Fetch last week's sign-ups, compare them with the week before, then draft the email.");
        yield return "I'll pull last week's sign-ups first.";
        await Task.Delay(300, ct);

        yield return new ChatUpdate(Status: "Querying metrics");
        yield return ChatUpdate.ToolStarted("call-1", "query_metrics", "{\"metric\": \"signups\", ");
        await Task.Delay(250, ct);
        yield return ChatUpdate.ToolArgs("call-1", "\"range\": \"last_7_days\", \"by\": \"day\"}");
        await Task.Delay(900, ct);
        yield return ChatUpdate.ToolEnded("call-1", "{\"total\": 1346, \"previous\": 1141, \"days\": [182, 204, 197, 268, 241, 133, 121]}");
        yield return ChatUpdate.Usage("demo-model", inputTokens: 1240, outputTokens: 86);

        yield return new ChatUpdate(Status: "Writing");
        foreach (var word in "Sign-ups rose **18%** on the week before, to 1,346, with a peak on Thursday after the launch post.".Split(' '))
        {
            await Task.Delay(30, ct);
            yield return word + " ";
        }

        yield return ChatUpdate.View("signups", Week, "Sign-ups by day");
        await Task.Delay(300, ct);

        // The tool waits for approval: the approval names its call id, so a Reject ends the call as
        // Skipped (it never ran) and Stop ends it as Cancelled, never as Done or failed.
        yield return new ChatUpdate(Status: "");
        yield return ChatUpdate.ToolStarted("call-2", "send_email", "{\"to\": \"team@example.com\", \"subject\": \"Weekly sign-ups: up 18%\"}");
        yield return ChatUpdate.ApprovalAsked("approve-1", "Email this summary to the team?",
            "To: team@example.com (3 people)\nSubject: Weekly sign-ups: up 18%", callId: "call-2");
        var approved = await request.WaitForApprovalAsync("approve-1", ct);

        if (approved)
        {
            yield return new ChatUpdate(Status: "Sending");
            await Task.Delay(700, ct);
            yield return ChatUpdate.ToolEnded("call-2", "Sent to 3 recipients.");
            yield return new ChatUpdate(Text: "Done: the summary is in the team's inbox.", Status: "");
        }
        else
        {
            yield return "Understood, I won't send it. The summary above is yours to share.";
        }

        yield return ChatUpdate.Usage("demo-model", inputTokens: 420, outputTokens: 64, cachedInputTokens: 1180);
    }

    // A run's steps for the Run details sheet: what kind, how it ended, how long, what came out.
    private static string StepStatus(ChatRunStep step) => (step.Kind, step.Status) switch
    {
        (ChatRunStepKind.Guardrail, ChatRunStepStatus.Done) => "passed",
        (_, ChatRunStepStatus.Blocked) => "blocked",
        (_, ChatRunStepStatus.Running) => "running",
        (_, ChatRunStepStatus.Error) => "failed",
        (_, ChatRunStepStatus.Cancelled) => "stopped",
        (_, ChatRunStepStatus.Rejected) => "rejected",
        (_, ChatRunStepStatus.Skipped) => "skipped",
        (ChatRunStepKind.Approval, _) => "approved",
        _ => "done",
    };

    private static Icon StepIcon(ChatRunStepKind kind) => kind switch
    {
        ChatRunStepKind.Guardrail => BzGlyphs.Shield,
        ChatRunStepKind.Tool => BzGlyphs.Tool,
        ChatRunStepKind.Approval => BzGlyphs.CircleCheck,
        _ => BzGlyphs.Sparkles,
    };

    private static Node Step(ChatRunStep step) => Li(
        Attr("data-slot", "run-step"),
        Attr("data-kind", step.Kind.ToString().ToLowerInvariant()),
        Attr("data-status", StepStatus(step)),
        Class("flex min-w-0 flex-col gap-1.5 border-b py-3 last:border-b-0"),
        Div(Class("flex min-w-0 items-center gap-2 text-sm"),
            new BzIcon { Icon = StepIcon(step.Kind), Attributes = [Class("size-4 shrink-0 text-muted-foreground"), Attr("aria-hidden", "true")] },
            Span(Class("min-w-0 truncate font-medium"), step.Name),
            new BzBadge
            {
                Variant = step.Status switch { ChatRunStepStatus.Error => BadgeVariant.Destructive, ChatRunStepStatus.Blocked => BadgeVariant.Warning, _ => BadgeVariant.Secondary },
                Attributes = [Attr("data-slot", "run-step-status"), Class("shrink-0")],
                ChildContent = new Slot(() => StepStatus(step)),
            },
            Span(Class("ms-auto shrink-0 text-xs tabular-nums text-muted-foreground"),
                step.Duration is { } d ? $"{d.TotalSeconds:0.0} s" : "")),
        step.Output is { Length: > 0 } output
            ? new BzCodeBlock
            {
                Size = CodeBlockSize.Sm,
                ChildContent = new Slot(() => new BzCodeBlockContent { Code = output, Attributes = [Class("max-h-32 px-3 py-2")] }),
            }.Render()
            : Spread());

    public static Node Build()
    {
        // The views replies may show. BlaizioNw.Ui knows no charts of its own here: register any
        // component (this small chart, a plot, a data grid) under a name the responder uses.
        var views = new ChatViews().Register<SignupDay[]>("signups", days => new BzChart<SignupDay>
        {
            Data = days,
            Label = d => d.Day,
            Width = 600,
            Height = 300,
            AriaLabel = "Sign-ups by day",
            Series = [new BzChartBarSeries<SignupDay> { Name = "Sign-ups", Value = d => d.Count }],
            Grid = new BzChartGrid(),
            XAxis = new BzChartXAxis(),
            YAxis = new BzChartYAxis(),
            Tooltip = new BzChartTooltip(),
        }.Render());

        // Your own prices, per million tokens; nothing is built in.
        var pricing = new ChatPricing().Add("demo-model", inputPerMillion: 3m, outputPerMillion: 15m, cachedInputPerMillion: 0.3m);

        var session = new ChatSession(Agent);

        // The run inspector: Full usage detail makes the summary a button that opens it.
        var detailsOpen = new Signal<bool>(false);
        var shown = new Signal<ChatRun?>(null);
        var details = new BzSheet
        {
            Open = detailsOpen,
            ChildContent = new Slot(() => new BzSheetContent
            {
                Side = PanelSide.End,
                Attributes = [Attr("data-slot", "run-details"), Class("w-full! gap-0! sm:max-w-md!")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetHeader
                    {
                        Attributes = [Class("border-b pe-12")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetTitle { ChildContent = new Slot(() => "Run details") },
                            new BzSheetDescription { ChildContent = new Slot(() => Text(() => shown.Value is { } r ? $"{r.Outcome}, {r.Steps.Count} steps" : "")) },
                        }),
                    },
                    Div(Class("min-h-0 flex-1 overflow-auto px-4"),
                        Ul(Attr("data-slot", "run-steps"), Class("flex min-w-0 flex-col"),
                            Each(() => shown.Value?.Steps ?? Array.Empty<ChatRunStep>(), s => s.Id, Step))),
                }),
            }),
        };

        return Div(Style("display:flex;flex-direction:column;width:40rem;max-width:100%;height:40rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
            Attr("id", "agent-demo"),
            new BzChat
            {
                Session = session,
                Views = views,
                // Each text part renders as Markdown; only the newest shows the caret.
                ReplyContent = new Slot<ChatMessage>(m => new BzMarkdown
                {
                    Text = new Prop<string>(() => m.Text.Value),
                    Streaming = new Prop<bool>(() => m.TextStreaming),
                }),
                UsageDetail = ChatUsageDetail.Full,
                Pricing = pricing,
                OnRunOpen = reply =>
                {
                    shown.Value = reply.Run;
                    detailsOpen.Value = true;
                },
                Suggestions = ["Summarise last week's sign-ups and email the team", BlockedPrompt],
                // The suggestions stay as chips above the prompt once the conversation has started.
                SuggestionsMode = ChatSuggestionsMode.Keep,
                AbovePrompt = new Slot(() => Div(Attr("id", "agent-note"), Class("flex min-w-0 items-center gap-1.5 text-xs text-muted-foreground"),
                    new BzIcon { Icon = BzGlyphs.InfoCircle, Attributes = [Class("size-3.5 shrink-0"), Attr("aria-hidden", "true")] },
                    Span(Class("min-w-0"), "A scripted agent: try Stop, Reject, or the blocked request."))),
                AllowAttachments = false,
                Header = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Class("size-4 text-muted-foreground")] },
                    Span(Class("text-sm font-medium"), "Agent"),
                    Div(Class("ms-auto")),
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("agent-new")],
                        OnClick = session.Clear,
                        ChildContent = new Slot(() => "New chat"),
                    },
                }),
            },
            details);
    }
}
