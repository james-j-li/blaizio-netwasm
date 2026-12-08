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

    // A scripted agent, no network: a status, a tool call with streamed arguments, text, a chart, an
    // approval it waits on, and token usage. In an app these updates come from your server, which runs
    // the model and its tools and streams back what happened.
    private static async IAsyncEnumerable<ChatUpdate> Agent(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return new ChatUpdate(Status: "Planning");
        await Task.Delay(400, ct);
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
        foreach (var word in "Sign-ups rose 18% on the week before, to 1,346, with a peak on Thursday after the launch post.".Split(' '))
        {
            await Task.Delay(30, ct);
            yield return word + " ";
        }

        yield return ChatUpdate.View("signups", Week, "Sign-ups by day");
        await Task.Delay(300, ct);

        yield return new ChatUpdate(Status: "");
        yield return ChatUpdate.ApprovalAsked("approve-1", "Email this summary to the team?", "To: team@example.com (3 people)\nSubject: Weekly sign-ups: up 18%");
        var approved = await request.WaitForApprovalAsync("approve-1", ct);

        if (approved)
        {
            yield return new ChatUpdate(Status: "Sending");
            yield return ChatUpdate.ToolStarted("call-2", "send_email", "{\"to\": \"team@example.com\", \"subject\": \"Weekly sign-ups: up 18%\"}");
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
        return Div(Style("display:flex;flex-direction:column;width:40rem;max-width:100%;height:40rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
            Attr("id", "agent-demo"),
            new BzChat
            {
                Session = session,
                Views = views,
                UsageDetail = ChatUsageDetail.Summary,
                Pricing = pricing,
                Suggestions = ["Summarise last week's sign-ups and email the team"],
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
            });
    }
}
