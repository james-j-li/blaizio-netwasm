using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// The home page. Everything in the showcase is a real component, wired to real state: the page is
/// the demo. Kept to components that render the same before the app starts (prerendering) as after.
/// </summary>
public static class LandingPage
{
    private const string Usage = """
        using BlaizioNw.Browser;
        using BlaizioNw.Ui;
        using NetWasm.UI;
        using static NetWasm.UI.Html;

        BrowserApp.Start(new App(), new Services().AddBlaizio(), "#app");

        public sealed class App : Component
        {
            protected override Node Build() =>
                new BzDialog
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogTrigger { ChildContent = new Slot(() => "Edit profile") },
                        new BzDialogContent
                        {
                            ChildContent = new Slot(() => new BzDialogTitle
                            {
                                ChildContent = new Slot(() => "Focus is trapped, Esc closes, focus returns."),
                            }),
                        },
                    }),
                };
        }
        """;

    private const string InstallCommands = """
        dotnet add package BlaizioNw.Ui
        dotnet add package BlaizioNw.Browser

        # As you need them: BzPlot, BzDataGrid (and its charts), the scheduler
        dotnet add package BlaizioNw.Plot.Browser
        dotnet add package BlaizioNw.Grid.Browser
        dotnet add package BlaizioNw.Grid.Charts
        dotnet add package NetWasmScheduler.Timeline --prerelease
        """;

    private const string GlobalJson = """
        {
          "sdk": {
            "version": "10.0.303",
            "rollForward": "latestFeature"
          },
          "msbuild-sdks": { "NetWasm.Sdk": "0.17.0" }
        }
        """;

    public static Node Build()
    {
        SiteJs.SetTitle("BlaizioNw - accessible components for NetWasm.UI");
        return Main(Id("main"), Class("flex-1"),
            Hero(),
            Install(),
            Showcase(),
            Features(),
            Categories(),
            Family(),
            CallToAction());
    }

    // ---- hero -------------------------------------------------------------------------------------

    private static Node Hero() =>
        Section(Class("relative overflow-hidden border-b border-border"),
            Div(Class("hero-glow pointer-events-none absolute inset-0"), Attr("aria-hidden", "true")),
            Div(Class("relative mx-auto flex max-w-4xl flex-col items-center gap-6 px-4 pt-20 pb-16 text-center sm:px-6 sm:pt-28"),
                Link("/components",
                    Class("inline-flex items-center gap-2 rounded-full border border-border bg-background/70 px-3 py-1 text-sm text-muted-foreground transition-colors hover:text-foreground"),
                    Span(Class("size-1.5 rounded-full bg-primary"), Attr("aria-hidden", "true")),
                    $"{Catalog.ComponentCount} components, all in C#",
                    new BzIcon { Icon = BzGlyphs.ChevronRight, Attributes = [Class("size-3.5")] }),
                H1(Class("m-0 text-4xl font-bold tracking-tight text-balance sm:text-6xl"),
                    "Accessible components, ", Span(Class("hero-accent"), "written in C#.")),
                P(Class("m-0 max-w-2xl text-lg text-balance text-muted-foreground sm:text-xl"),
                    "BlaizioNw brings Blaizio's component library to NetWasm.UI: keyboard, focus and screen-reader behaviour built in, a polished look on CSS variables, and nothing but C# in your app."),
                Div(Class("flex flex-wrap items-center justify-center gap-3"),
                    new BzButton
                    {
                        Size = ButtonSize.Lg,
                        RenderAs = new Slot<BzRenderProps>(p => Link("/components", Spread(p.Attributes), Id("cta-components"),
                            "Browse components", new BzIcon { Icon = BzGlyphs.ArrowRight, Attributes = [Class("size-4")] })),
                    }.Render(),
                    new BzButton
                    {
                        Size = ButtonSize.Lg,
                        Variant = ButtonVariant.Outline,
                        RenderAs = new Slot<BzRenderProps>(p => Link(DashboardExample.Base, Spread(p.Attributes), Id("cta-example"), "See an example app")),
                    }.Render(),
                    new BzButton
                    {
                        Size = ButtonSize.Lg,
                        Variant = ButtonVariant.Outline,
                        RenderAs = new Slot<BzRenderProps>(p => Link(ErpExample.Base, Spread(p.Attributes), Id("cta-erp"), "Try the ERP example")),
                    }.Render(),
                    new BzButton
                    {
                        Size = ButtonSize.Lg,
                        Variant = ButtonVariant.Outline,
                        RenderAs = new Slot<BzRenderProps>(p => A(Spread(p.Attributes), Href(Links.Repository), Attr("target", "_blank"), Attr("rel", "noopener"),
                            new BzIcon { Icon = SiteIcons.Github, Attributes = [Class("size-4")] }, "GitHub")),
                    }.Render()),
                Div(Class("mt-6 w-full max-w-3xl text-start"),
                    new BzCodeBlock
                    {
                        Attributes = [Class("shadow-xl shadow-primary/5")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzCodeBlockTitle { ChildContent = new Slot(() => "App.cs") },
                                    new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                                }),
                            },
                            new BzCodeBlockContent { Code = Usage, Language = "csharp" },
                        }),
                    })));

    // ---- install ----------------------------------------------------------------------------------

    private static Node Install() =>
        Section(Id("install"), Class("mx-auto max-w-7xl px-4 pt-20 sm:px-6"), Attr("aria-labelledby", "install-title"),
            SectionHeading("install-title", "Install from NuGet",
                "Your app is a NetWasm.UI app on the .NET SDK 10.0.303 or later. The scheduler has its own releases, prereleases for now."),
            Div(Class("mx-auto flex max-w-3xl min-w-0 flex-col gap-4"),
                CodeCard("Terminal", InstallCommands, "bash"),
                CodeCard("global.json", GlobalJson, "json"),
                P(Class("m-0 text-sm text-muted-foreground"),
                    "Then call ", Code("AddBlaizio()"), " when the app starts; ", Code("blaizio.css"),
                    " is linked for you. The full walk-through, with ", Code("index.html"), " and publishing, is in ",
                    A(Href(Links.Repository + "/blob/claude/charming-dirac-nf3ecn/docs/getting-started.md"), Class("font-medium text-foreground underline underline-offset-4"),
                        Attr("target", "_blank"), Attr("rel", "noopener"), "Getting started"),
                    ".")));

    private static Node CodeCard(string title, string code, string language) =>
        new BzCodeBlock
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzCodeBlockHeader
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzCodeBlockTitle { ChildContent = new Slot(() => title) },
                        new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                    }),
                },
                new BzCodeBlockContent { Code = code, Language = language },
            }),
        }.Render();

    // ---- showcase ---------------------------------------------------------------------------------

    private static Node Showcase() =>
        Section(Class("mx-auto max-w-7xl px-4 py-20 sm:px-6"), Attr("aria-labelledby", "showcase-title"),
            SectionHeading("showcase-title", "Live, not screenshots",
                "Every control below is the real component. Tab through it, use the arrow keys, switch the theme."),
            Div(Id("showcase"), Class("grid items-start gap-4 md:grid-cols-2 lg:grid-cols-3"),
                Div(Class("flex flex-col gap-4"), SignUpCard(), TeamCard()),
                Div(Class("flex flex-col gap-4"), RevenueCard(), SettingsCard()),
                Div(Class("flex flex-col gap-4 md:col-span-2 lg:col-span-1"), CalendarCard(), FaqCard())));

    private static Node ShowcaseCard(string title, string? description, Content body, Content? action = null) =>
        new BzCard
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzCardHeader
                {
                    ChildContent = new Slot(() =>
                    {
                        var parts = new List<Content> { new BzCardTitle { ChildContent = new Slot(() => title) } };
                        if (description is not null)
                        {
                            parts.Add(new BzCardDescription { ChildContent = new Slot(() => description) });
                        }

                        if (action is not null)
                        {
                            var a = action.Value;
                            parts.Add(new BzCardAction { ChildContent = new Slot(() => a) });
                        }

                        return parts.ToArray();
                    }),
                },
                new BzCardContent { ChildContent = new Slot(() => body) },
            }),
        }.Render();

    private static Node SignUpCard()
    {
        var name = new Signal<string>("");
        var plan = new Signal<string?>("pro");
        var updates = new Signal<bool>(true);
        var created = new Signal<bool>(false);

        return ShowcaseCard("Create an account", "Start building in minutes.",
            Div(Class("flex flex-col gap-4"),
                Div(Class("flex flex-col gap-2"),
                    new BzLabel { For = "signup-name", ChildContent = new Slot(() => "Name") },
                    new BzInputText { Value = name, Placeholder = "Ada Lovelace", Attributes = [Id("signup-name")] }),
                Div(Class("flex flex-col gap-2"),
                    new BzLabel { ChildContent = new Slot(() => "Plan") },
                    new BzSelect
                    {
                        Value = plan,
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSelectTrigger
                            {
                                AriaLabel = "Plan",
                                Attributes = [Class("w-full")],
                                ChildContent = new Slot(() => new BzSelectValue { Placeholder = "Choose a plan" }),
                            },
                            new BzSelectContent
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    PlanItem("hobby", "Hobby"),
                                    PlanItem("pro", "Pro"),
                                    PlanItem("team", "Team"),
                                }),
                            },
                        }),
                    }),
                Div(Class("flex items-center justify-between gap-4 rounded-lg border border-border p-3"),
                    Div(Class("flex flex-col"),
                        Span(Class("text-sm font-medium"), "Product updates"),
                        Span(Class("text-xs text-muted-foreground"), "One email a month.")),
                    new BzSwitch { Checked = updates, AriaLabel = "Product updates" }),
                new BzButton
                {
                    Attributes = [Class("w-full")],
                    OnClick = () => created.Value = true,
                    ChildContent = new Slot(() => (Content)Text(() => created.Value
                        ? "Welcome" + (string.IsNullOrWhiteSpace(name.Value) ? "" : ", " + name.Value) + "!"
                        : "Create account")),
                }));
    }

    private static BzSelectItem PlanItem(string value, string label) =>
        new() { Value = value, ChildContent = new Slot(() => label) };

    private sealed record Month(string Name, double Revenue);

    private static readonly Month[] Months =
    [
        new("Jan", 18), new("Feb", 26), new("Mar", 22), new("Apr", 31), new("May", 28), new("Jun", 39),
    ];

    private static Node RevenueCard() =>
        ShowcaseCard("Revenue", "January - June",
            Div(Class("flex flex-col gap-4"),
                Div(Class("flex items-end gap-3"),
                    Span(Class("text-3xl font-bold tracking-tight"), "$164k"),
                    new BzBadge { Variant = BadgeVariant.Success, ChildContent = new Slot(() => "+12.4%") }),
                new BzChart<Month>
                {
                    Data = new Signal<IReadOnlyList<Month>>(Months),
                    Label = m => m.Name,
                    AriaLabel = "Revenue by month, thousands of dollars",
                    Series = [new BzChartBarSeries<Month> { Name = "Revenue", Value = m => m.Revenue }],
                    XAxis = new BzChartXAxis(),
                    Tooltip = new BzChartTooltip(),
                    Attributes = [Class("h-40")],
                }));

    private static Node SettingsCard()
    {
        var volume = new Signal<double>(62);
        var upload = new Signal<double?>(72);
        return ShowcaseCard("Settings", null,
            new BzTabs
            {
                DefaultValue = "sound",
                ChildContent = new Slot(() => new Content[]
                {
                    new BzTabsList
                    {
                        AriaLabel = "Settings",
                        Attributes = [Class("w-full")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzTabsTrigger { Value = "sound", ChildContent = new Slot(() => "Sound") },
                            new BzTabsTrigger { Value = "text", ChildContent = new Slot(() => "Text") },
                            new BzTabsTrigger { Value = "sync", ChildContent = new Slot(() => "Sync") },
                        }),
                    },
                    new BzTabsContent
                    {
                        Value = "sound",
                        ChildContent = new Slot(() => Div(Class("flex flex-col gap-3 pt-4"),
                            Div(Class("flex items-center justify-between text-sm"),
                                Span("Volume"), Span(Class("tabular-nums text-muted-foreground"), Text(() => Math.Round(volume.Value) + "%"))),
                            new BzSlider { Value = volume, AriaLabel = "Volume" })),
                    },
                    new BzTabsContent
                    {
                        Value = "text",
                        ChildContent = new Slot(() => Div(Class("flex flex-col gap-3 pt-4 text-sm"),
                            Span("Alignment and style"),
                            Div(Class("flex flex-wrap gap-2"),
                                new BzToggleGroup
                                {
                                    SelectionMode = SelectionMode.Single,
                                    DefaultValue = "left",
                                    Variant = ToggleVariant.Outline,
                                    Attributes = [Attr("aria-label", "Alignment")],
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        new BzToggleGroupItem { Value = "left", ChildContent = new Slot(() => "Left") },
                                        new BzToggleGroupItem { Value = "center", ChildContent = new Slot(() => "Center") },
                                        new BzToggleGroupItem { Value = "right", ChildContent = new Slot(() => "Right") },
                                    }),
                                }))),
                    },
                    new BzTabsContent
                    {
                        Value = "sync",
                        ChildContent = new Slot(() => Div(Class("flex flex-col gap-3 pt-4 text-sm"),
                            Div(Class("flex items-center justify-between"),
                                Span("Uploading photos"), Span(Class("tabular-nums text-muted-foreground"), Text(() => Math.Round(upload.Value ?? 0) + "%"))),
                            new BzProgress { Value = upload, AriaLabel = "Upload" },
                            new BzButton
                            {
                                Variant = ButtonVariant.Outline,
                                Size = ButtonSize.Sm,
                                Attributes = [Class("self-start")],
                                OnClick = () => upload.Value = upload.Value >= 100 ? 10 : Math.Min(100, (upload.Value ?? 0) + 15),
                                ChildContent = new Slot(() => "Continue"),
                            })),
                    },
                }),
            });
    }

    private static Node TeamCard() =>
        ShowcaseCard("Team", "Invite people to work with you.",
            Div(Class("flex flex-col gap-1"),
                Person("AL", "Ada Lovelace", "ada@example.com", "Owner"),
                Person("GH", "Grace Hopper", "grace@example.com", "Editor"),
                Person("AT", "Alan Turing", "alan@example.com", "Viewer")));

    private static Node Person(string initials, string name, string email, string role) =>
        Div(Class("flex items-center gap-3 rounded-lg px-1 py-2"),
            new BzAvatar
            {
                ChildContent = new Slot(() => new BzAvatarFallback { ChildContent = new Slot(() => initials) }),
            },
            Div(Class("flex min-w-0 flex-1 flex-col"),
                Span(Class("truncate text-sm font-medium"), name),
                Span(Class("truncate text-xs text-muted-foreground"), email)),
            new BzBadge { Variant = BadgeVariant.Outline, ChildContent = new Slot(() => role) });

    private static Node CalendarCard() =>
        new BzCard
        {
            Attributes = [Class("items-center")],
            ChildContent = new Slot(() => new BzCardContent
            {
                Attributes = [Class("flex justify-center")],
                ChildContent = new Slot(() => new BzCalendar
                {
                    Value = new Signal<DateTime?>(new DateTime(2026, 12, 18)),
                    Today = new DateTime(2026, 12, 5),
                    DefaultMonth = new DateTime(2026, 12, 1),
                }),
            }),
        }.Render();

    private static Node FaqCard() =>
        ShowcaseCard("Questions", null,
            new BzAccordion
            {
                SelectionMode = SelectionMode.Single,
                Collapsible = true,
                DefaultValue = "blazor",
                ChildContent = new Slot(() => new Content[]
                {
                    Faq("blazor", "Is this Blazor?", "No. NetWasm.UI compiles C# ahead of time to WebAssembly; components build their DOM once and signals update only what changed."),
                    Faq("js", "Do I need Node or npm?", "No. The styles ship as one plain CSS file and the behaviour scripts are bundled in the package."),
                    Faq("theme", "Can I restyle it?", "Every colour and radius is a CSS variable. Set them and every component follows, dark mode included."),
                }),
            });

    private static BzAccordionItem Faq(string value, string question, string answer) => new()
    {
        Value = value,
        ChildContent = new Slot(() => new Content[]
        {
            new BzAccordionTrigger { ChildContent = new Slot(() => question) },
            new BzAccordionContent { ChildContent = new Slot(() => P(Class("m-0 text-muted-foreground"), answer)) },
        }),
    };

    // ---- features ---------------------------------------------------------------------------------

    private static Node Features() =>
        Section(Class("border-y border-border bg-muted/40"), Attr("aria-labelledby", "features-title"),
            Div(Class("mx-auto max-w-7xl px-4 py-20 sm:px-6"),
                SectionHeading("features-title", "Built the way components should be",
                    "Behaviour, accessibility and looks, each in its own layer, so you can take as much as you need."),
                Div(Class("grid gap-4 sm:grid-cols-2 lg:grid-cols-4"),
                    Feature(SiteIcons.Layers, "Headless and styled",
                        "BlaizioNw.Base is behaviour only: roles, state and focus, no CSS. BlaizioNw.Ui adds the look on top."),
                    Feature(SiteIcons.Keyboard, "Accessible by default",
                        "Arrow keys, Home and End, typeahead, focus traps that give focus back, and the ARIA a screen reader needs."),
                    Feature(BzGlyphs.Palette, "Themeable with CSS variables",
                        "Colours and radii are variables. Light and dark are built in; your brand is a dozen lines of CSS."),
                    Feature(SiteIcons.Bolt, "C# all the way down",
                        "Components are plain C# classes compiled to WebAssembly. No JavaScript framework, no Node in your build."))));

    private static Node Feature(Icon icon, string title, string body) =>
        Div(Class("flex flex-col gap-3 rounded-2xl border border-border bg-card p-6 text-card-foreground"),
            Span(Class("flex size-10 items-center justify-center rounded-xl bg-primary/10 text-primary"), Attr("aria-hidden", "true"),
                new BzIcon { Icon = icon, Attributes = [Class("size-5")] }),
            H3(Class("m-0 text-base font-semibold"), title),
            P(Class("m-0 text-sm text-muted-foreground"), body));

    // ---- categories -------------------------------------------------------------------------------

    private static Node Categories() =>
        Section(Class("mx-auto max-w-7xl px-4 py-20 sm:px-6"), Attr("aria-labelledby", "categories-title"),
            SectionHeading("categories-title", "Everything an application needs",
                "From buttons to data tables, date pickers to command palettes."),
            Div([Class("grid gap-4 sm:grid-cols-2 lg:grid-cols-3"), .. Catalog.Categories.Select(c => (Content)CategoryCard(c))]));

    private static Node CategoryCard(string category)
    {
        var entries = Array.FindAll(Catalog.All, e => e.Category == category);
        return Div(Class("flex flex-col gap-3 rounded-2xl border border-border p-5"),
            Div(Class("flex items-baseline justify-between"),
                H3(Class("m-0 text-base font-semibold"), category),
                Span(Class("text-sm text-muted-foreground"), entries.Length.ToString(System.Globalization.CultureInfo.InvariantCulture))),
            Div([Class("flex flex-wrap gap-x-3 gap-y-1.5 text-sm"),
                .. entries.Select(e => e.Live is { } live
                    // A demo on Pawtrace's own site: a link out, in a new tab, 44px tall on a touch screen.
                    ? (Content)A(External.Attrs(live), Attr("data-component", e.Slug),
                        Class("relative inline-flex items-center gap-1 text-muted-foreground underline-offset-4 hover:text-foreground hover:underline after:absolute after:-inset-x-1.5 after:-inset-y-[3px] pointer-coarse:after:-inset-y-3"),
                        e.Label, External.Marker("size-3"))
                    : Link(e.Href, Class("relative text-muted-foreground underline-offset-4 hover:text-foreground hover:underline after:absolute after:-inset-x-1.5 after:-inset-y-[3px]"), e.Label))]),
            // The links to a family kit's demos (Pawtrace's, in AI) say where they go.
            Spread(entries.Where(e => e.Kit is not null).GroupBy(e => e.Kit!).Select(g => (Content)P(
                Attr("data-slot", "category-kit"), Attr("data-kit", g.Key),
                Class("m-0 mt-auto border-t border-border pt-3 text-xs text-pretty text-muted-foreground"),
                Labels(g.Select(e => e.Label).ToArray()) + " open the live demos of ",
                A(Href(g.Key == "Pawtrace" ? Links.Pawtrace : Links.Repository), Attr("target", "_blank"), Attr("rel", "noopener"),
                    Class("font-medium text-foreground underline-offset-4 hover:underline"), g.Key),
                ", the family's AI agent UI kit on BlaizioNw, on its own site in a new tab.")).ToArray()));
    }

    // "A", "A and B", "A, B and C".
    private static string Labels(string[] labels) =>
        labels.Length < 2 ? string.Concat(labels) : string.Join(", ", labels[..^1]) + " and " + labels[^1];

    // ---- the family -------------------------------------------------------------------------------

    private static Node Family() =>
        Section(Class("mx-auto max-w-7xl px-4 pb-20 sm:px-6"), Attr("aria-labelledby", "family-title"),
            SectionHeading("family-title", "The family", "Bigger pieces built on NetWasm.UI that take this theme."),
            Div(Class("mx-auto flex max-w-3xl flex-col gap-4"),
                FamilyCard("Scheduler", "/scheduler",
                    "A resource timeline: drag and resize, lanes, dependency lines, the critical path, levelling and undo, " +
                    "smooth at 100,000 events. One engine for the browser and the server.",
                    more: Div(Id("landing-scheduler-more"), Class("flex flex-wrap gap-x-4 gap-y-1 pt-1 text-sm"),
                        Link(SchedulerAssistantPage.Href, Class(MoreLink), "Ask the schedule"),
                        Link(SchedulerMyPage.Href, Class(MoreLink), "My schedule on a phone"),
                        Link(SchedulerShowcasePage.Href, Class(MoreLink), "Everything together"),
                        A(External.Attrs(Links.SchedulerSite), Class(MoreLink + " gap-1"), Id("landing-scheduler-site"), "The scheduler's own site and docs", External.Marker()))),
                FamilyCard("Plot", "/plot",
                    "A chart for millions of points: line, area, scatter and bars, with smooth zoom and pan, live data " +
                    "and a navigator. C# picks what to draw, WebGL2 draws it."),
                FamilyCard("Data Grid", "/grid",
                    "A virtualized grid for a million rows: sort, filter, group, select, edit with undo, CSV export and " +
                    "the full keyboard model, with sparkline columns and a chart panel."),
                FamilyCard("Pawtrace", Links.PawtraceSite,
                    "See what your AI agent is doing: a live agent flow with guardrails, tools, approvals and replay, " +
                    "replies that show charts and tables over a million rows, and the tokens, cost and errors of every run. " +
                    "A separate kit on BlaizioNw's chat, with its demos on its own site.",
                    external: true)));

    private const string MoreLink = "inline-flex min-h-11 items-center font-medium text-foreground underline-offset-4 hover:underline sm:min-h-0";

    private static Node FamilyCard(string title, string href, string body, bool external = false, Node? more = null) =>
        Div(Class("flex flex-col gap-4 rounded-2xl border border-border p-6 sm:flex-row sm:items-center"),
            Div(Class("flex flex-1 flex-col gap-1.5"),
                H3(Class("m-0 text-lg font-semibold"), title),
                P(Class("m-0 text-sm text-muted-foreground"), body),
                more ?? Spread()),
            new BzButton
            {
                Variant = ButtonVariant.Outline,
                RenderAs = new Slot<BzRenderProps>(p => external
                    ? A(Spread(p.Attributes), External.Attrs(href), Attr("data-family", title), "Try it live", External.Marker())
                    : Link(href, Spread(p.Attributes), "Try it live")),
            }.Render());

    // ---- call to action ---------------------------------------------------------------------------

    private static Node CallToAction() =>
        Section(Class("mx-auto max-w-7xl px-4 pb-24 sm:px-6"),
            Div(Class("relative overflow-hidden rounded-3xl border border-border bg-primary px-6 py-14 text-center text-primary-foreground sm:px-12"),
                H2(Class("m-0 text-3xl font-bold tracking-tight"), "Open a component and read its code"),
                P(Class("mx-auto mt-3 mb-8 max-w-xl opacity-85"),
                    "Each page shows the live demos and the exact C# that renders them, ready to copy."),
                new BzButton
                {
                    Size = ButtonSize.Lg,
                    Variant = ButtonVariant.Secondary,
                    RenderAs = new Slot<BzRenderProps>(p => Link("/components", Spread(p.Attributes), "Browse all components")),
                }.Render()));

    private static Node SectionHeading(string id, string title, string subtitle) =>
        Div(Class("mx-auto mb-10 flex max-w-2xl flex-col gap-3 text-center"),
            H2(Id(id), Class("m-0 text-3xl font-bold tracking-tight sm:text-4xl"), title),
            P(Class("m-0 text-lg text-muted-foreground"), subtitle));
}
