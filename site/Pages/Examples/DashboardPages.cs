using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.DashboardData;

namespace Site;

/// <summary>The pages of the dashboard example, each a nested route of <see cref="DashboardExample"/>.</summary>
internal static class DashboardPages
{
    private const string Base = DashboardExample.Base;

    // ---- overview -----------------------------------------------------------------------------

    public static Node Overview()
    {
        var range = new Signal<string>("30d");
        return Div(Class("contents"),
            new BzPageHeader
            {
                Title = "Overview",
                Description = "How Acme Inc is doing, at a glance.",
                Actions = new Slot(() => new Content[]
                {
                    new BzSegmentedControl { Value = range, Small = true, Label = "Range", Options = [new("7d", "7d"), new("30d", "30d"), new("90d", "90d")] },
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        RenderAs = new Slot<BzRenderProps>(p => Link(Base + "/issues", Spread(p.Attributes), new BzIcon { Icon = BzGlyphs.Plus }, "New issue")),
                    },
                }),
            },
            Div(Id("dashboard-stats"), Class("grid gap-4 sm:grid-cols-2 xl:grid-cols-4"),
                new BzStatCard { Label = "Revenue", Value = "$48,210", Delta = "12.4%", Trend = Trend.Up, DeltaLabel = "vs last period", Icon = DashboardIcons.Coin, Sparkline = [31, 33, 32, 36, 38, 37, 41, 44, 48] },
                new BzStatCard { Label = "Active users", Value = "2,318", Delta = "4.1%", Trend = Trend.Up, DeltaLabel = "vs last period", Icon = DashboardIcons.Users, Sparkline = Weeks.Select(w => w.Active).ToArray() },
                new BzStatCard { Label = "Deployments", Value = "184", Delta = "3", Trend = Trend.Down, DeltaLabel = "vs last period", Icon = DashboardIcons.Rocket, Sparkline = [22, 25, 24, 21, 26, 23, 22, 20] },
                new BzStatCard { Label = "Error rate", Value = "0.42%", Delta = "0.08pt", Trend = Trend.Up, UpIsGood = false, DeltaLabel = "vs last period", Icon = DashboardIcons.Activity, Sparkline = [0.3, 0.32, 0.29, 0.35, 0.38, 0.36, 0.42] }),
            Div(Class("grid gap-4 lg:grid-cols-3"),
                Panel("Signups", "New and active accounts per week", Class("lg:col-span-2"),
                    new BzChart<Week>
                    {
                        Data = Weeks,
                        Label = w => w.Label,
                        AriaLabel = "Signups per week",
                        Series =
                        [
                            new BzChartAreaSeries<Week> { Name = "Signups", Value = w => w.Signups, Curved = true, Gradient = true },
                        ],
                        Grid = new BzChartGrid(),
                        XAxis = new BzChartXAxis(),
                        YAxis = new BzChartYAxis(),
                        Tooltip = new BzChartTooltip(),
                    }),
                Panel("Recent activity", null, Spread(), ActivityFeed(4))),
            Panel("Deployments", "The latest builds across projects", Spread(), DeploymentsTable()),
            Panel("Schedule", "This week's jobs across the crews", Spread(), DashboardSchedule.Build()));
    }

    private static Node DeploymentsTable() => new BzTable
    {
        ContainerAriaLabel = "Deployments",
        ChildContent = new Slot(() => new Content[]
        {
            new BzTableHeader
            {
                ChildContent = new Slot(() => new BzTableRow
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        Head("Project"), Head("Status"), Head("Branch"), Head("Commit"), Head("Age", "text-end"),
                    }),
                }),
            },
            new BzTableBody
            {
                ChildContent = new Slot(() => Deployments.Select(d => (Content)new BzTableRow
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        Cell(Span(Class("font-medium"), d.Project)),
                        Cell(new BzStatus { Tone = d.Tone, Label = d.State, Pulse = d.State == "Building" }.Render()),
                        Cell(Code(Class("font-mono text-xs text-muted-foreground"), d.Branch)),
                        Cell(Code(Class("font-mono text-xs text-muted-foreground"), d.Commit)),
                        Cell(Span(Class("tabular-nums text-muted-foreground"), d.Age + " ago"), "text-end"),
                    }),
                }).ToArray()),
            },
        }),
    }.Render();

    // ---- issues -------------------------------------------------------------------------------

    public static Node Issues()
    {
        var view = new Signal<string>("list");
        var scope = new Signal<string>("all");
        var search = new Signal<string>("");
        var filters = new Signal<IReadOnlyList<AppliedFilter>>(Array.Empty<AppliedFilter>());

        List<Issue> Visible()
        {
            var f = filters.Value;
            bool Pass(string field, string value) => !f.Any(x => x.Field == field) || f.Any(x => x.Field == field && x.Value == value);
            var q = search.Value.Trim();
            return DashboardData.Issues.Where(i =>
                (scope.Value == "all" || (scope.Value == "active" ? i.Status is "Todo" or "In progress" : i.Status == "Backlog")) &&
                Pass("status", i.Status) && Pass("priority", i.Priority) && Pass("owner", i.Owner) &&
                (q.Length == 0 || i.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || i.Key.Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        return Div(Class("contents"),
            new BzPageHeader
            {
                Title = "Issues",
                Description = "Everything the team is working on.",
                Actions = new Slot(() => new BzButton { Size = ButtonSize.Sm, ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Plus }, Span("New issue") }) }),
                Tabs = new Slot(() => new BzNavTabs
                {
                    Selected = scope,
                    Label = "Issue views",
                    Items = [new("All issues", "all", Count: DashboardData.Issues.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)), new("Active", "active"), new("Backlog", "backlog")],
                }),
            },
            new BzFilterBar
            {
                Filters = filters,
                Search = search,
                SearchPlaceholder = "Search issues",
                Attributes = [Id("issues-filters")],
                Fields =
                [
                    new("status", "Status", Statuses),
                    new("priority", "Priority", ["Urgent", "High", "Medium", "Low"]),
                    new("owner", "Owner", ["Ada", "Grace", "Linus", "Margaret"]),
                ],
                End = new Slot(() => new BzSegmentedControl
                {
                    Value = view,
                    Small = true,
                    Options = [new("list", Icon: DashboardIcons.List) { AriaLabel = "List" }, new("board", Icon: DashboardIcons.Board) { AriaLabel = "Board" }],
                }),
            },
            When(() => view.Value == "list", () => IssueList(Visible), () => IssueBoard(Visible)));
    }

    private static Node IssueList(Func<List<Issue>> visible) =>
        Div(Id("issue-list"), Class("overflow-hidden rounded-xl border border-border/70 bg-card"),
            When(() => visible().Count == 0,
                () => P(Class("m-0 px-4 py-10 text-center text-sm text-muted-foreground"), "No issues match these filters."),
                () => Ul(Class("m-0 list-none divide-y divide-border/60 p-0"),
                    Each(visible, i => i.Key, i => Li(Class("flex items-center gap-3 px-4 py-2.5 text-sm hover:bg-muted/40"),
                        PriorityDot(i.Priority),
                        Span(Class("w-20 shrink-0 font-mono text-xs text-muted-foreground"), i.Key),
                        Span(Class("min-w-0 flex-1 truncate"), i.Title),
                        Span(Class("hidden sm:inline-flex"), new BzStatus { Soft = true, Tone = StatusToneOf(i.Status), Label = i.Status }.Render()),
                        Span(Class("hidden w-20 text-xs text-muted-foreground md:inline"), i.Owner),
                        Span(Class("w-8 text-end text-xs tabular-nums text-muted-foreground"), i.Updated))))));

    private static Node IssueBoard(Func<List<Issue>> visible) =>
        Div(Id("issue-board"), Class("grid gap-4 md:grid-cols-2 xl:grid-cols-4"),
            Spread(Statuses.Select(status => (Content)Div(Class("flex flex-col gap-2 rounded-xl bg-muted/50 p-2"),
                Div(Class("flex items-center gap-2 px-1 py-1 text-sm font-medium"),
                    new BzStatusDot { Tone = StatusToneOf(status) },
                    Span(status),
                    Span(Class("ms-auto text-xs tabular-nums text-muted-foreground"), Text(() => visible().Count(i => i.Status == status).ToString(System.Globalization.CultureInfo.InvariantCulture)))),
                Each(() => visible().Where(i => i.Status == status).ToList(), i => i.Key, i => Div(
                    Class("flex flex-col gap-2 rounded-lg border border-border/70 bg-card p-3 text-sm shadow-xs"),
                    Span(Class("font-mono text-xs text-muted-foreground"), i.Key),
                    Span(i.Title),
                    Div(Class("flex items-center justify-between text-xs text-muted-foreground"),
                        Span(Class("inline-flex items-center gap-1.5"), PriorityDot(i.Priority), i.Priority),
                        Span(i.Owner)))))).ToArray()));

    private static Node PriorityDot(string priority) => new BzStatusDot
    {
        Tone = priority switch { "Urgent" => StatusTone.Danger, "High" => StatusTone.Warning, "Medium" => StatusTone.Info, _ => StatusTone.Neutral },
    }.Render();

    private static StatusTone StatusToneOf(string status) => status switch
    {
        "Done" => StatusTone.Success,
        "In progress" => StatusTone.Primary,
        "Todo" => StatusTone.Info,
        _ => StatusTone.Neutral,
    };

    // ---- projects -----------------------------------------------------------------------------

    public static Node Projects() => Div(Class("contents"),
        new BzPageHeader
        {
            Title = "Projects",
            Description = "Six projects, two need attention.",
            Actions = new Slot(() => new BzButton { Size = ButtonSize.Sm, Variant = ButtonVariant.Outline, ChildContent = new Slot(() => "New project") }),
        },
        Div(Id("project-grid"), Class("grid gap-4 sm:grid-cols-2 xl:grid-cols-3"),
            Spread(DashboardData.Projects.Select(p => (Content)Div(
                Class("flex flex-col gap-4 rounded-xl border border-border/70 bg-card p-4"),
                Div(Class("flex items-start justify-between gap-2"),
                    Div(Class("flex items-center gap-3"),
                        Span(Class("flex size-9 items-center justify-center rounded-lg bg-primary/10 font-semibold text-primary"), p.Name.Substring(0, 1)),
                        Div(Class("flex flex-col"),
                            Span(Class("text-sm font-semibold"), p.Name),
                            Span(Class("text-xs text-muted-foreground"), p.Lead))),
                    new BzStatus { Soft = true, Tone = p.Tone, Label = p.State }.Render()),
                Div(Class("flex flex-col gap-1.5"),
                    Div(Class("flex justify-between text-xs text-muted-foreground"), Span("Progress"), Span(Class("tabular-nums"), p.Progress + "%")),
                    new BzProgress { Value = p.Progress, AriaLabel = p.Name + " progress" }.Render()),
                Div(Class("flex items-center justify-between border-t border-border/60 pt-3 text-xs text-muted-foreground"),
                    Span("Due " + p.Due),
                    Span(Class("tabular-nums"), (p.Progress / 10) + " of 10 milestones")))).ToArray())));

    // ---- activity -----------------------------------------------------------------------------

    public static Node Activity() => Div(Class("contents"),
        new BzPageHeader { Title = "Activity", Description = "What happened across the workspace." },
        Div(Class("max-w-2xl"), ActivityFeed(int.MaxValue)));

    private static Node ActivityFeed(int count)
    {
        (StatusTone Tone, Icon? Icon, Content Title, string Time, string? Detail)[] events =
        [
            (StatusTone.Success, BzGlyphs.Check, Span(Strong("Ada"), " deployed ", Code("web@main")), "2m", "Production · 48s"),
            (StatusTone.Info, DashboardIcons.Rocket, Span("Build started for ", Code("api@feat/rate-limit")), "4m", null),
            (StatusTone.Danger, BzGlyphs.X, Span("Build failed on ", Code("web@fix/safari-auth")), "38m", "TypeError in AuthCallback.cs:42"),
            (StatusTone.Primary, null, Span(Strong("Grace"), " assigned ACM-141 to ", Strong("Ada")), "5h", null),
            (StatusTone.Neutral, null, Span(Strong("Linus"), " commented on ACM-138"), "1d", "\"The sheet should open with ? too.\""),
            (StatusTone.Warning, BzGlyphs.AlertTriangle, Span("Billing v2 moved to ", Strong("At risk")), "1d", null),
            (StatusTone.Success, BzGlyphs.Check, Span(Strong("Margaret"), " closed ACM-125"), "1w", "SSO with Entra ID"),
        ];
        return new BzTimeline
        {
            ChildContent = new Slot(() => events.Take(count).Select(e => (Content)new BzTimelineItem
            {
                Tone = e.Tone,
                Icon = e.Icon,
                Title = new Slot(() => e.Title),
                Time = e.Time + " ago",
                ChildContent = e.Detail is null ? null : new Slot(() => e.Detail),
            }).ToArray()),
        }.Render();
    }

    // ---- settings -----------------------------------------------------------------------------

    public static Node Settings() => Div(Class("contents"),
        new BzPageHeader
        {
            Title = "Settings",
            Description = "Manage the Acme Inc workspace.",
            Tabs = new Slot(() => new BzNavTabs
            {
                Label = "Settings sections",
                Attributes = [Id("settings-tabs")],
                Items =
                [
                    new("General", Base + "/settings"),
                    new("Members", Base + "/settings/members", Count: Members.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    new("Billing", Base + "/settings/billing"),
                ],
            }),
        },
        // Nested again, relative to /settings.
        Routes(
            () => P(Class("m-0 text-sm text-muted-foreground"), "No such settings page."),
            Route("/", _ => General()),
            Route("/members", _ => MembersPage()),
            Route("/billing", _ => Billing())));

    private static Node General()
    {
        var name = new Signal<string>("Acme Inc");
        var slug = new Signal<string>("acme");
        return Div(Class("grid gap-6 lg:grid-cols-3"),
            Div(Class("flex flex-col gap-1 lg:col-span-1"),
                H2(Class("m-0 text-base font-semibold"), "Workspace"),
                P(Class("m-0 text-sm text-muted-foreground"), "The name and address your team sees.")),
            Div(Class("flex flex-col gap-4 rounded-xl border border-border/70 bg-card p-4 lg:col-span-2"),
                FieldRow("ws-name", "Name", new BzInputText { Value = name, Attributes = [Id("ws-name")] }.Render()),
                FieldRow("ws-url", "URL", Div(Class("flex items-center gap-2"),
                    Span(Class("text-sm text-muted-foreground"), "acme.dev/"),
                    new BzInputText { Value = slug, Attributes = [Id("ws-url")] })),
                SwitchRow("Weekly digest", "Email a summary every Monday.", true),
                SwitchRow("Public status page", "Anyone with the link can see uptime.", false),
                Div(Class("flex justify-end gap-2 border-t border-border/60 pt-4"),
                    new BzButton { Variant = ButtonVariant.Ghost, Size = ButtonSize.Sm, ChildContent = new Slot(() => "Cancel") },
                    new BzButton { Size = ButtonSize.Sm, ChildContent = new Slot(() => "Save changes") })),
            Div(Class("flex flex-col gap-1 lg:col-span-1"),
                H2(Class("m-0 text-base font-semibold"), "Details"),
                P(Class("m-0 text-sm text-muted-foreground"), "Read-only facts about this workspace.")),
            Div(Class("rounded-xl border border-border/70 bg-card px-4 lg:col-span-2"),
                new BzDescriptionList
                {
                    Attributes = [Class("[&>[data-slot=description-item]:first-child]:border-t-0")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDescriptionItem { Term = "Workspace ID", ChildContent = new Slot(() => Code(Class("font-mono text-xs"), "ws_7Hq2c9")) },
                        new BzDescriptionItem { Term = "Region", ChildContent = new Slot(() => "Stockholm (eu-north-1)") },
                        new BzDescriptionItem { Term = "Created", ChildContent = new Slot(() => "March 4, 2024") },
                        new BzDescriptionItem { Term = "Status", ChildContent = new Slot(() => new BzStatus { Tone = StatusTone.Success, Label = "All systems normal" }) },
                    }),
                }));
    }

    private static Node MembersPage() => Div(Class("overflow-hidden rounded-xl border border-border/70 bg-card"),
        new BzTable
        {
            ContainerAriaLabel = "Members",
            ChildContent = new Slot(() => new Content[]
            {
                new BzTableHeader { ChildContent = new Slot(() => new BzTableRow { ChildContent = new Slot(() => new Content[] { Head("Name"), Head("Role"), Head("Last seen", "text-end") }) }) },
                new BzTableBody
                {
                    ChildContent = new Slot(() => Members.Select(m => (Content)new BzTableRow
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            Cell(Div(Class("flex items-center gap-3"),
                                new BzAvatar { Size = AvatarSize.Sm, ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => ScopeOption.InitialsOf(m.Name)) }) },
                                Div(Class("flex flex-col"), Span(Class("font-medium"), m.Name), Span(Class("text-xs text-muted-foreground"), m.Email)))),
                            Cell(new BzBadge { Variant = m.Role == "Owner" ? BadgeVariant.Default : BadgeVariant.Secondary, ChildContent = new Slot(() => m.Role) }.Render()),
                            Cell(m.Seen == "Online" ? new BzStatus { Tone = StatusTone.Success, Label = "Online", Attributes = [Class("justify-end")] }.Render() : Span(Class("text-muted-foreground"), m.Seen), "text-end"),
                        }),
                    }).ToArray()),
                },
            }),
        });

    private static Node Billing()
    {
        var step = new Signal<int>(1);
        StepperStep[] steps = [new("Choose plan", "Pro, monthly"), new("Payment", "Card or invoice"), new("Confirm")];
        return Div(Class("flex flex-col gap-6"),
            Div(Class("grid gap-4 sm:grid-cols-3"),
                new BzStatCard { Label = "Plan", Value = "Pro", DeltaLabel = "$20 per seat, monthly" },
                new BzStatCard { Label = "Seats", Value = "4 of 10", DeltaLabel = "6 available" },
                new BzStatCard { Label = "Next invoice", Value = "$80.00", DeltaLabel = "January 1, 2027" }),
            Div(Id("upgrade-flow"), Class("flex flex-col gap-6 rounded-xl border border-border/70 bg-card p-4 sm:p-6"),
                Div(Class("flex flex-col gap-1"),
                    H2(Class("m-0 text-base font-semibold"), "Upgrade to Enterprise"),
                    P(Class("m-0 text-sm text-muted-foreground"), "SSO enforcement, audit logs and a 99.99% SLA.")),
                new BzStepper { Steps = steps, Current = step, OnStepClick = i => step.Value = i },
                Div(Class("flex justify-end gap-2"),
                    new BzButton { Variant = ButtonVariant.Outline, Size = ButtonSize.Sm, OnClick = () => step.Value = Math.Max(0, step.Value - 1), ChildContent = new Slot(() => "Back") },
                    new BzButton
                    {
                        Size = ButtonSize.Sm,
                        OnClick = () => step.Value = Math.Min(steps.Length - 1, step.Value + 1),
                        ChildContent = new Slot(() => Text(() => step.Value == steps.Length - 1 ? "Confirm upgrade" : "Continue")),
                    })));
    }

    // ---- shared -------------------------------------------------------------------------------

    private static Node Panel(string title, string? description, Content extra, Content body) =>
        El("section", Class("flex min-w-0 flex-col gap-4 rounded-xl border border-border/70 bg-card p-4"), extra,
            Div(Class("flex flex-col gap-0.5"),
                H2(Class("m-0 text-sm font-semibold"), title),
                description is null ? Spread() : P(Class("m-0 text-xs text-muted-foreground"), description)),
            body);

    private static Content Head(string label, string? classes = null) =>
        new BzTableHead { Attributes = classes is null ? [] : [Class(classes)], ChildContent = new Slot(() => label) };

    private static Content Cell(Content body, string? classes = null) =>
        new BzTableCell { Attributes = classes is null ? [] : [Class(classes)], ChildContent = new Slot(() => body) };

    private static Node FieldRow(string id, string label, Content control) =>
        Div(Class("grid gap-1.5 sm:grid-cols-[8rem_1fr] sm:items-center"),
            new BzLabel { For = id, ChildContent = new Slot(() => label) },
            control);

    private static Node SwitchRow(string title, string description, bool on) =>
        Div(Class("flex items-center justify-between gap-4"),
            Div(Class("flex flex-col"),
                Span(Class("text-sm font-medium"), title),
                Span(Class("text-xs text-muted-foreground"), description)),
            new BzSwitch { DefaultChecked = on, AriaLabel = title });
}
