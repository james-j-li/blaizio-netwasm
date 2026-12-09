using BlaizioNw.Ui;
using NetWasm.UI;
using Pawtrace.Demos;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The pages from Pawtrace (external/pawtrace), the family's AI agent UI kit built on BlaizioNw:
/// /components/agent-flow (the scripted support agent beside the agent debugger) and
/// /components/ask-your-data (the scripted analyst whose replies are views). Each is a component page's
/// frame (sidebar, breadcrumb, header, neighbours) around the demo from Pawtrace.Demos, placed in a box
/// with a definite height, then the code that makes it. ?fast=1 shortens the scripted agents' waits
/// (tests/e2e/pawtrace.mjs).
/// </summary>
public static class PawtracePage
{
    private const string AgentFlowCode = """
        using BlaizioNw.Ui;
        using Pawtrace;

        // The agent as it is built: what the flow draws, and lights up as a run goes.
        var blueprint = new AgentBlueprint("Support agent")
        {
            Model = "gpt-4.1",
            Guardrails = [new AgentGuardrail("pii_filter", GuardrailStage.Input)],
            Tools =
            [
                new AgentTool("lookup_customer", "Finds the customer."),
                new AgentTool("issue_refund", "Refunds an order.") { RequiresApproval = true },
            ],
        };

        // Your agent: a ChatResponder, or AgUiResponder.Create(...) for one that speaks AG-UI.
        var session = new ChatSession(responder);

        // The chat beside the debugger (flow, waterfall, replay); Chat | Flow on a phone.
        Div(Class("flex h-[40rem] flex-col"), new PtAgentWorkspace
        {
            Blueprint = blueprint,
            Session = session,
            Chat = new Slot(() => new BzChat { Session = session }),
            Debugger = new Slot(() => new PtAgentDebugger { Blueprint = blueprint, Session = session }),
        }.Render());
        """;

    private const string AskYourDataCode = """
        using BlaizioNw.Ui;
        using Pawtrace;
        using Pawtrace.Data;
        using Pawtrace.Views;

        // Where the app builds its services: the chart and the grid the views draw with.
        new Services().AddBlaizio().AddBlaizioPlot().AddBlaizioGrid();

        // The rows stay in the app; a view names its dataset by id.
        var source = new InMemoryChatDataSource().Add(orders);
        var views = PawtraceViews.Register(new ChatViews(), source);
        new BzChat { Session = session, Views = views };

        // The agent asks for a view with a tool call (show_chart, show_table, show_stats,
        // show_timeline): checked against the data first; result.Result goes back to the model.
        var result = await PawtraceViewTools.Default.RunAsync("show_chart", argumentsJson, source);

        // Or a view of your own in a reply:
        var chart = new ChartSpec
        {
            Title = "Revenue by region",
            Dataset = "regions",
            X = "region",
            Y = ["revenue"],
            Kind = ChartKind.Bar,
        };
        yield return ChatUpdate.View(ViewKinds.Chart, chart);
        """;

    /// <summary>/components/agent-flow.</summary>
    public static Node AgentFlow(Entry entry) => Build(entry,
        "agent-flow",
        SupportAgentDemo.Render(Options(Links.PawtraceSite + "how-it-works")),
        [
            "Pick Refund: the input guardrails pass, the agent looks the customer and the order up, asks a Billing sub-agent what to refund, then asks you to approve. Approve or decline in the chat and watch the flow finish.",
            "Parcel shows a tool that fails and how the agent falls back; Injection is stopped by a guardrail before the model sees it.",
            "Press a node for its calls, open Waterfall for each step's time and tokens, and replay a finished run with the scrubber.",
        ],
        AgentFlowCode,
        "Blueprint and workspace");

    /// <summary>/components/ask-your-data.</summary>
    public static Node AskYourData(Entry entry) => Build(entry,
        "ask-your-data",
        DataAnalystDemo.Render(Options(Links.Pawtrace + "/blob/main/docs/views.md")),
        [
            "1M-row chart plots a year of cold-room readings, made in your browser; zoom and pan it once expanded.",
            "Bar chart + table compares regions and lists the largest orders; Timeline lists the year's incidents.",
            "Bad spec, fixed: the analyst asks for a column that does not exist, gets the error card, and corrects itself.",
        ],
        AskYourDataCode,
        "Views in chat");

    // How the site places a demo: under the page's own h1, the guide on Pawtrace's site, side by side
    // only from xl (the sidebar takes room from the content area below that).
    private static DemoOptions Options(string howItWorks) => new()
    {
        FullHeight = false,
        HowItWorksHref = howItWorks,
        Fast = SiteJs.Query("fast") == "1",
        Breakpoint = 1280,
        ChatSize = 40,
        ChatMaxWidth = 0,
    };

    private static Node Build(Entry entry, string id, Node demo, string[] tries, string code, string codeTitle)
    {
        SiteJs.SetTitle($"{entry.Label} - BlaizioNw");
        var index = Array.IndexOf(Catalog.All, entry);
        var previous = index > 0 ? Catalog.All[index - 1] : null;
        var next = index < Catalog.All.Length - 1 ? Catalog.All[index + 1] : null;
        const string LinkClass = "font-medium text-foreground underline underline-offset-4";

        return Div(Class("mx-auto flex w-full max-w-7xl flex-1 gap-10 px-4 sm:px-6"),
            El("aside", Class("sticky top-14 hidden h-[calc(100dvh-3.5rem)] w-56 shrink-0 overflow-y-auto py-8 pe-2 lg:block"),
                ComponentNav.Build()),
            Main(Id("main"), Attr("data-page", "pawtrace-" + id), Class("min-w-0 flex-1 py-8 lg:py-10"),
                Nav(Class("mb-4 flex items-center gap-1.5 text-sm text-muted-foreground"), Attr("aria-label", "Breadcrumb"),
                    Link("/components", Class("relative hover:text-foreground after:absolute after:inset-x-0 after:-inset-y-1.5"), "Components"),
                    new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5")] },
                    Span(Class("text-foreground"), Attr("aria-current", "page"), entry.Label)),
                Div(Class("mb-6 flex flex-col gap-3"),
                    Div(Class("flex flex-wrap items-center gap-2"),
                        new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => entry.Category) },
                        new BzBadge { Variant = BadgeVariant.Outline, Attributes = [Attr("data-slot", "kit-badge")], ChildContent = new Slot(() => "From Pawtrace") }),
                    H1(Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), entry.Label),
                    P(Class("m-0 max-w-2xl text-lg text-muted-foreground"), entry.Blurb),
                    P(Attr("data-slot", "pawtrace-intro"), Class("m-0 max-w-3xl text-sm text-pretty text-muted-foreground"),
                        A(Href(Links.Pawtrace), Attr("target", "_blank"), Attr("rel", "noopener"), Class(LinkClass), "Pawtrace"),
                        " is the family's UI kit for agent-powered apps: an agent flow view, a run inspector and views in chat. " +
                        "It is a separate kit built on BlaizioNw, its chat and its theme; the demo below is its own, scripted and running in your browser. " +
                        "More on ",
                        A(Href(Links.PawtraceSite), Attr("target", "_blank"), Attr("rel", "noopener"), Class(LinkClass), "Pawtrace's site"),
                        ".")),
                // The demo needs a definite height: the screen under the header, within bounds. On a phone
                // it runs edge to edge.
                Section(Attr("aria-label", entry.Label + " demo"),
                    Div(Id("pawtrace-demo"), Attr("data-demo", id),
                        Class("-mx-4 flex h-[calc(100dvh-5rem)] max-h-[56rem] min-h-[30rem] min-w-0 flex-col overflow-clip border-y border-border bg-background " +
                              "sm:mx-0 sm:rounded-xl sm:border sm:shadow-sm lg:h-[calc(100dvh-6.5rem)]"),
                        demo)),
                Section(Class("mt-10 flex max-w-3xl flex-col gap-3"), Attr("aria-labelledby", "pawtrace-try"),
                    H2(Id("pawtrace-try"), Class("m-0 text-xl font-semibold tracking-tight"), "Things to try"),
                    Ul([Class("m-0 flex list-disc flex-col gap-1.5 ps-5 text-sm text-pretty text-muted-foreground"),
                        .. tries.Select(t => (Content)Li(t))])),
                Section(Class("mt-10 flex max-w-3xl min-w-0 flex-col gap-3"), Attr("aria-labelledby", "pawtrace-use"),
                    H2(Id("pawtrace-use"), Class("m-0 text-xl font-semibold tracking-tight"), "Use it"),
                    P(Class("m-0 text-sm text-pretty text-muted-foreground"),
                        "Pawtrace is an early preview, not on NuGet yet: reference its projects from ",
                        A(Href(Links.Pawtrace), Attr("target", "_blank"), Attr("rel", "noopener"), Class(LinkClass), "its repository"),
                        ". It reads BlaizioNw's chat model (a reply's parts and its run record) and holds no model SDK or key: your server talks to the model."),
                    new BzCodeBlock
                    {
                        Attributes = [Id("pawtrace-code")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzCodeBlockTitle { ChildContent = new Slot(() => codeTitle) },
                                    new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                                }),
                            },
                            new BzCodeBlockContent { Code = code, Language = "csharp" },
                        }),
                    }),
                Div(Class("mt-12 grid gap-4 border-t border-border pt-8 sm:grid-cols-2"),
                    previous is null ? Div() : ComponentPage.Neighbour(previous, "Previous", alignEnd: false),
                    next is null ? Div() : ComponentPage.Neighbour(next, "Next", alignEnd: true))));
    }
}
