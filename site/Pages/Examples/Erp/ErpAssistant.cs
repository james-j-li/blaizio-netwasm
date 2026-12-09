using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The ERP example's assistant panel: a sheet on the right (the whole screen on a phone) holding a
/// <see cref="BzChat"/> over <see cref="ErpAi.Session"/>, opened by the top bar's Ask AI button or by a
/// page's own button, which sends its prompt as it opens. Replies render as Markdown, charts in replies
/// use the example's BzChart, and a finished reply can offer an action (save to Notes, show in a table).
/// </summary>
internal static class ErpAssistant
{
    /// <summary>Whether the panel is open.</summary>
    public static readonly Signal<bool> Open = new(false);

    /// <summary>Opens the panel and asks <paramref name="prompt"/> (unless a reply is still being written).</summary>
    public static void Ask(string prompt)
    {
        Open.Value = true;
        if (!ErpAi.Session.Busy.Value)
        {
            _ = ErpAi.Session.SendAsync(prompt);
        }
    }

    /// <summary>The top bar's button: "Ask AI" beside a sparkle, the sparkle alone on a phone.</summary>
    public static Node TopBarButton() => new BzButton
    {
        Variant = ButtonVariant.Outline,
        Size = ButtonSize.Sm,
        Attributes = [Id("erp-ask-ai"), Attr("aria-label", "Ask AI (scripted)"), Class("pointer-coarse:size-11 sm:pointer-coarse:w-auto pointer-coarse:px-3")],
        OnClick = () => Open.Value = true,
        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, Span(Class("hidden sm:inline"), "Ask AI") }),
    }.Render();

    /// <summary>A page's own button that opens the panel with a prompt about what the page shows.</summary>
    public static Node PromptButton(string id, string label, string prompt) => new BzButton
    {
        Variant = ButtonVariant.Outline,
        Size = ButtonSize.Sm,
        Attributes = [Id(id), Attr("data-erp", "ask"), Class("pointer-coarse:h-11")],
        OnClick = () => Ask(prompt),
        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, label }),
    }.Render();

    private static bool Wide() => BrowserReadings.MatchMedia?.Invoke("(min-width: 768px)") ?? true;

    // The charts a reply may draw: bars of actual against budget, and a balance against a floor. Both are
    // ErpPoint charts, so they reuse the code the example's pages already download.
    private static readonly ChatViews Views = new ChatViews()
        .Register<ErpPoint[]>("erp-bars", points => new BzChart<ErpPoint>
        {
            Data = points,
            Label = p => p.Label,
            AriaLabel = "Actual and budget",
            Width = 480,
            Height = 260,
            Series =
            [
                new BzChartBarSeries<ErpPoint> { Name = "Actual", Value = p => p.A },
                new BzChartBarSeries<ErpPoint> { Name = "Budget", Value = p => p.B },
            ],
            ValueFormatter = ErpData.Short,
            Grid = new BzChartGrid(),
            XAxis = new BzChartXAxis(),
            YAxis = new BzChartYAxis { Formatter = v => ErpData.Short(v).Replace("NOK ", "", StringComparison.Ordinal) },
            Tooltip = new BzChartTooltip(),
            Legend = new BzChartLegend(),
        }.Render())
        .Register<ErpPoint[]>("erp-line", points => new BzChart<ErpPoint>
        {
            Data = points,
            Label = p => p.Label,
            AriaLabel = "Closing balance by week",
            Width = 480,
            Height = 260,
            Series =
            [
                new BzChartBarSeries<ErpPoint> { Name = "Closing balance", Value = p => p.A },
                new BzChartLineSeries<ErpPoint> { Name = "Covenant floor", Value = p => p.B },
            ],
            ValueFormatter = ErpData.Short,
            Grid = new BzChartGrid(),
            XAxis = new BzChartXAxis(),
            YAxis = new BzChartYAxis { Formatter = v => ErpData.Millions(v) + "M" },
            Tooltip = new BzChartTooltip(),
            Legend = new BzChartLegend(),
        }.Render());

    /// <summary>The panel, built once with the shell.</summary>
    public static Node Sheet()
    {
        var wide = Wide();
        return new BzSheet
        {
            Open = Open,
            ChildContent = new Slot(() => new BzSheetContent
            {
                Side = wide ? PanelSide.End : PanelSide.Bottom,
                Attributes =
                [
                    Id("erp-assistant"),
                    Class(wide ? "w-full! gap-0! sm:max-w-xl!" : "h-dvh! max-h-dvh! gap-0!"),
                ],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetHeader
                    {
                        Attributes = [Class("border-b pe-12")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetTitle { ChildContent = new Slot(() => "Northwind assistant") },
                            new BzSheetDescription
                            {
                                Attributes = [Id("erp-assistant-note")],
                                ChildContent = new Slot(() => "Scripted: no model, no network. It answers a fixed set of prompts with the example's own data, " +
                                    "to show an agent's tools, approvals and guardrails."),
                            },
                        }),
                    },
                    Div(Class("min-h-0 flex-1"),
                        new BzChat
                        {
                            Session = ErpAi.Session,
                            Views = Views,
                            AriaLabel = "Conversation with the assistant",
                            Placeholder = "Ask about Northwind's books",
                            AllowAttachments = false,
                            Suggestions = ErpAi.Suggestions,
                            SuggestionsMode = ChatSuggestionsMode.Keep,
                            UsageDetail = ChatUsageDetail.Summary,
                            ReplyContent = new Slot<ChatMessage>(m => new BzMarkdown
                            {
                                Text = new Prop<string>(() => m.Text.Value),
                                Streaming = new Prop<bool>(() => m.TextStreaming),
                                Size = MarkdownSize.Sm,
                            }),
                            ReplyActions = new Slot<ChatMessage>(m => ReplyAction(m)),
                            Header = new Slot(() => new Content[]
                            {
                                new BzBadge { Variant = BadgeVariant.Secondary, ChildContent = new Slot(() => "Scripted demo") },
                                Div(Class("ms-auto")),
                                new BzButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ButtonSize.Sm,
                                    Attributes = [Id("erp-assistant-new"), Class("pointer-coarse:h-11")],
                                    OnClick = ErpAi.Session.Clear,
                                    ChildContent = new Slot(() => "New chat"),
                                },
                            }),
                            Empty = new Slot(() => Div(Class("flex max-w-sm flex-col items-center gap-2"),
                                new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Class("size-6 text-muted-foreground")] },
                                P(Class("m-0 text-sm text-muted-foreground"),
                                    "Pick a prompt. Each one runs a fixed script: a guardrail, tool calls, sometimes an approval or a chart, " +
                                    "then a Markdown answer. Press Stop at any time."))),
                        }),
                }),
            }),
        }.Render();
    }

    // A finished reply's own action, by what it is about.
    private static Node ReplyAction(ChatMessage m)
    {
        var text = m.Text.Peek();
        if (text.Contains("## November close", StringComparison.Ordinal))
        {
            return Action("erp-ai-save-note", "Save to Notes", () =>
            {
                var id = ErpNotesPage.Add(text);
                Open.Value = false;
                BzNav.Go(ErpExample.P("notes/" + id));
            });
        }

        if (text.Contains("## Five unusual postings", StringComparison.Ordinal))
        {
            return Action("erp-ai-show-table", "Show in table", () =>
            {
                Open.Value = false;
                ErpStatsPage.ShowFiltered(ErpAi.AnomalyFilters);
            });
        }

        return Span(Class("hidden"));
    }

    private static Node Action(string id, string label, Action run) => new BzButton
    {
        Variant = ButtonVariant.Outline,
        Size = ButtonSize.Xs,
        Attributes = [Id(id), Class("ms-1 pointer-coarse:h-11 pointer-coarse:px-3")],
        OnClick = run,
        ChildContent = new Slot(() => label),
    }.Render();
}
