using Gallery.Sections;
using NetWasm.UI;

namespace Site;

/// <summary>A live demo on a component page: what it renders, and the file its source is published as.</summary>
public sealed record Demo(Func<Node> Build, string SourceFile);

/// <summary>
/// One documented component. Labels, blurbs and categories follow Blaizio's docs navigation
/// (upstream <c>docs/Blaizio.Docs/DocsNav.cs</c>, MIT); the demos are the gallery's sections.
/// </summary>
public sealed record Entry(string Slug, string Label, string Blurb, string Category, Demo[] Demos)
{
    public string Href => "/components/" + Slug;

    /// <summary>The family kit the page comes from ("Pawtrace"), or null for a BlaizioNw component.</summary>
    public string? Kit { get; init; }

    /// <summary>
    /// The live demo on the kit's own site, for an entry that is a link out (Pawtrace's): every list opens it
    /// in a new tab, and its own route is a light page about it (<see cref="PawtracePage"/>). Null for a
    /// BlaizioNw component.
    /// </summary>
    public string? Live { get; init; }
}

/// <summary>Every component page, in display order. Add an entry when a gallery section is added.</summary>
public static class Catalog
{
    /// <summary>The category chips on the index, in this order.</summary>
    public static readonly string[] Categories = ["Actions", "Forms", "Display", "AI", "Feedback", "Layout", "Navigation", "Overlays", "Utilities"];

    private static Demo D(Func<Node> build, string section) => new(build, $"source/{section}Section.cs.txt");

    // A demo of Pawtrace, the family's AI agent UI kit: it runs on Pawtrace's own site, and the lists here
    // open it there in a new tab; nothing of Pawtrace is built into this site. Not a BlaizioNw component,
    // so the skills' reference (gen-reference.mjs) leaves it out.
    private static Entry Pawtrace(string slug, string label, string blurb, string live) =>
        new(slug, label, blurb, "AI", []) { Kit = "Pawtrace", Live = live };

    public static readonly Entry[] All =
    [
        new("accordion", "Accordion", "Vertically stacked, collapsible sections.", "Display", [D(AccordionSection.Build, "Accordion")]),
        Pawtrace("agent-flow", "Agent Flow", "An agent's run as a live flow: guardrails, tools, approvals, waterfall and replay.", Links.PawtraceFlow),
        Pawtrace("ai-usage", "AI Usage", "Tokens, cost, errors and latency across 100,000 agent runs, each one press from its waterfall.", Links.PawtraceUsage),
        new("alert", "Alert", "A callout for important messages.", "Feedback", [D(AlertSection.Build, "Alert")]),
        new("alert-dialog", "Alert Dialog", "A modal that interrupts for a response.", "Overlays", [D(AlertDialogSection.Build, "AlertDialog")]),
        new("app-shell", "App Shell", "The app frame: sidebar, top bar, page header and mobile bar.", "Layout", [D(AppShellSection.Build, "AppShell")]),
        Pawtrace("ask-your-data", "Ask Your Data", "Charts, tables, figures and timelines in chat replies, over a million rows.", Links.PawtraceData),
        new("aspect-ratio", "Aspect Ratio", "Constrain content to a fixed ratio.", "Layout", [D(AspectRatioSection.Build, "AspectRatio")]),
        new("attachment", "Attachment", "File cards with a drag-and-drop zone.", "Forms", [D(AttachmentSection.Build, "Attachment")]),
        new("avatar", "Avatar", "An image with a graceful fallback.", "Display", [D(AvatarSection.Build, "Avatar")]),
        new("badge", "Badge", "A small label for status or counts.", "Display", [D(BadgeSection.Build, "Badge")]),
        new("banner", "Banner", "A page-wide announcement strip.", "Feedback", [D(BannerSection.Build, "Banner")]),
        new("breadcrumb", "Breadcrumb", "The path to the current page.", "Navigation", [D(BreadcrumbSection.Build, "Breadcrumb")]),
        new("bubble", "Bubble", "Framed conversational chat bubbles.", "Display", [D(BubbleSection.Build, "Bubble")]),
        new("button", "Button", "A clickable action in several variants and sizes.", "Actions", [D(ButtonSection.Build, "Button")]),
        new("button-group", "Button Group", "Related buttons with merged edges.", "Actions", [D(ButtonGroupSection.Build, "ButtonGroup")]),
        new("calendar", "Calendar", "A culture-aware date-grid picker.", "Forms", [D(CalendarSection.Build, "Calendar")]),
        new("card", "Card", "A bordered surface that groups content.", "Display", [D(CardSection.Build, "Card")]),
        new("carousel", "Carousel", "A scroll-snap slideshow of items.", "Display", [D(CarouselSection.Build, "Carousel")]),
        new("chart", "Chart", "Pure-SVG bar, line, area, scatter, pie, radar, and radial charts.", "Display", [D(ChartSection.Build, "Chart")]),
        new("chat", "Chat", "A chat panel for any model: streaming replies, tool calls, approvals, views and usage.", "AI", [D(ChatSection.Build, "Chat"), D(AgentRunSection.Build, "AgentRun")]),
        new("checkbox", "Checkbox", "A toggle for a single option.", "Forms", [D(CheckboxSection.Build, "Checkbox")]),
        new("code-block", "Code Block", "Code, terminal output and diffs, with a copy button.", "Display", [D(CodeBlockSection.Build, "CodeBlock")]),
        new("collapsible", "Collapsible", "Show and hide a section of content.", "Display", [D(CollapsibleSection.Build, "Collapsible")]),
        new("color-area", "Color Area", "A two-dimensional saturation and value picker.", "Forms", [D(ColorAreaSection.Build, "ColorArea")]),
        new("color-picker", "Color Picker", "Pick a color, a gradient or a graded picture, from sliders or swatches.", "Forms", [D(ColorPickerSection.Build, "ColorPicker")]),
        new("combobox", "Combobox", "An input with an autocomplete list.", "Forms", [D(ComboboxSection.Build, "Combobox")]),
        new("command", "Command", "A command palette for fast actions.", "Actions", [D(CommandSection.Build, "Command")]),
        new("command-palette", "Command Palette", "An app-wide Ctrl/Cmd+K palette and a shortcuts sheet.", "Navigation", [D(CommandPaletteSection.Build, "CommandPalette")]),
        new("context-menu", "Context Menu", "A menu opened on right-click.", "Overlays", [D(ContextMenuSection.Build, "ContextMenu")]),
        new("copy-button", "Copy Button", "Copy text to the clipboard, with feedback.", "Actions", [D(CopyButtonSection.Build, "CopyButton")]),
        new("data-grid", "Data Grid", "A virtualized grid: sort, filter, group, edit, select, with sparklines and charts.", "Display", [D(DataGridSection.Build, "DataGrid")]),
        new("description-list", "Description List", "Term and value pairs for detail pages.", "Display", [D(DescriptionListSection.Build, "DescriptionList")]),
        new("dialog", "Dialog", "A window overlaid on the page.", "Overlays", [D(DialogSection.Build, "Dialog")]),
        new("direction", "Direction", "Right-to-left layouts from one setting.", "Utilities", [D(DirectionProviderSection.Build, "DirectionProvider")]),
        new("drawer", "Drawer", "A touch-friendly panel you drag to dismiss.", "Overlays", [D(DrawerSection.Build, "Drawer")]),
        new("dropdown-menu", "Dropdown Menu", "A menu of actions from a trigger.", "Overlays", [D(DropdownMenuSection.Build, "DropdownMenu")]),
        new("empty", "Empty", "A placeholder for states with nothing to show.", "Feedback", [D(EmptySection.Build, "Empty")]),
        new("field", "Field", "Label, control, hint and error together.", "Forms", [D(FieldSection.Build, "Field")]),
        new("filter-bar", "Filter Bar", "Removable filter chips and an add-filter menu.", "Forms", [D(FilterBarSection.Build, "FilterBar")]),
        new("hover-card", "Hover Card", "Preview content on hover.", "Overlays", [D(HoverCardSection.Build, "HoverCard")]),
        new("image", "Image", "A content image with load states.", "Display", [D(ImageSection.Build, "Image")]),
        new("input-color", "Input Color", "An inline color field.", "Forms", [D(InputColorSection.Build, "InputColor")]),
        new("input-date", "Input Date", "An inline date field.", "Forms", [D(InputDateSection.Build, "InputDate")]),
        new("input-group", "Input Group", "Group inputs with addons and buttons.", "Forms", [D(InputGroupSection.Build, "InputGroup")]),
        new("input-number", "Input Number", "A numeric input with steppers.", "Forms", [D(InputNumberSection.Build, "InputNumber")]),
        new("input-otp", "Input OTP", "A one-time-passcode entry field.", "Forms", [D(InputOtpSection.Build, "InputOtp")]),
        new("input-tags", "Input Tags", "Free-text tags as removable chips.", "Forms", [D(InputTagsSection.Build, "InputTags")]),
        new("input-text", "Input Text", "A single-line text input.", "Forms", [D(InputTextSection.Build, "InputText")]),
        new("input-time", "Input Time", "An inline time field.", "Forms", [D(InputTimeSection.Build, "InputTime")]),
        new("item", "Item", "A media, content and actions row.", "Display", [D(ItemSection.Build, "Item")]),
        new("kbd", "Kbd", "Renders a keyboard key.", "Utilities", [D(KbdSection.Build, "Kbd")]),
        new("label", "Label", "An accessible label for a control.", "Forms", [D(LabelSection.Build, "Label")]),
        new("mail", "Mail", "A mailbox: folders, a searchable list with bulk actions, threads with Markdown bodies, and a composer.", "Display", [D(MailSection.Build, "Mail")]),
        new("marker", "Marker", "Inline status rows and separators.", "Display", [D(MarkerSection.Build, "Marker")]),
        new("markdown", "Markdown", "Render Markdown safely: tables, task lists, code, streaming replies.", "Display", [D(MarkdownSection.Build, "Markdown")]),
        new("menubar", "Menubar", "A desktop-style application menu bar.", "Navigation", [D(MenubarSection.Build, "Menubar")]),
        new("message", "Message", "A conversation turn with avatar and bubbles.", "Display", [D(MessageSection.Build, "Message")]),
        new("message-scroller", "Message Scroller", "A chat transcript scroller for streaming.", "Display", [D(MessageScrollerSection.Build, "MessageScroller")]),
        new("nav-tabs", "Nav Tabs", "Tabs that are links, with an underline or pill look.", "Navigation", [D(NavTabsSection.Build, "NavTabs")]),
        new("navigation-menu", "Navigation Menu", "A bar with rich dropdown panels.", "Navigation", [D(NavigationMenuSection.Build, "NavigationMenu")]),
        new("notification-center", "Notification Center", "A bell with an unread count and a list.", "Overlays", [D(NotificationCenterSection.Build, "NotificationCenter")]),
        new("pagination", "Pagination", "Navigate between pages of content.", "Navigation", [D(PaginationSection.Build, "Pagination")]),
        new("panel", "Panel", "An in-flow side panel that pushes content.", "Layout", [D(PanelSection.Build, "Panel")]),
        new("popover", "Popover", "Floating content anchored to a trigger.", "Overlays", [D(PopoverSection.Build, "Popover")]),
        new("progress", "Progress", "Shows the completion of a task.", "Feedback", [D(ProgressSection.Build, "Progress")]),
        new("prompt-input", "Prompt Input", "A growing prompt box with attachments, Send and Stop.", "AI", [D(PromptInputSection.Build, "PromptInput")]),
        new("qr-code", "QR Code", "Themeable SVG QR codes.", "Display", [D(QrCodeSection.Build, "QrCode")]),
        new("radio-group", "Radio Group", "Pick one option from a set.", "Forms", [D(RadioGroupSection.Build, "RadioGroup")]),
        new("release-notes", "Release Notes", "A changelog people can read: filter chips, search, New marks and a What's new button.", "Display", [D(ReleaseNotesSection.Build, "ReleaseNotes")]),
        new("resizable", "Resizable", "Drag-to-resize panel groups.", "Layout", [D(ResizableSection.Build, "Resizable")]),
        new("rich-text-editor", "Rich Text Editor", "Write formatted text that saves as Markdown, with a source and split view.", "Forms", [D(RichTextEditorSection.Build, "RichTextEditor")]),
        new("scroll-area", "Scroll Area", "A styled, cross-browser scroll container.", "Display", [D(ScrollAreaSection.Build, "ScrollArea")]),
        new("segmented-control", "Segmented Control", "Pick one of a few views from joined segments.", "Forms", [D(SegmentedControlSection.Build, "SegmentedControl")]),
        new("select", "Select", "Choose one value from a dropdown.", "Forms", [D(SelectSection.Build, "Select")]),
        new("separator", "Separator", "A visual divider between content.", "Layout", [D(SeparatorSection.Build, "Separator")]),
        new("sheet", "Sheet", "A side panel for forms and secondary content.", "Overlays", [D(SheetSection.Build, "Sheet")]),
        new("sidebar", "Sidebar", "A composable application sidebar.", "Navigation", [D(SidebarSection.Build, "Sidebar")]),
        new("skeleton", "Skeleton", "A placeholder while content loads.", "Feedback", [D(SkeletonSection.Build, "Skeleton")]),
        new("slider", "Slider", "Pick a value from a range.", "Forms", [D(SliderSection.Build, "Slider")]),
        new("sortable", "Sortable", "Drag to reorder or swap items.", "Display", [D(SortableSection.Build, "Sortable")]),
        new("spinner", "Spinner", "A loading indicator.", "Feedback", [D(SpinnerSection.Build, "Spinner")]),
        new("stat-card", "Stat Card", "A key figure with its change and a sparkline.", "Display", [D(StatCardSection.Build, "StatCard")]),
        new("status", "Status", "A quiet coloured dot and label.", "Display", [D(StatusSection.Build, "Status")]),
        new("stepper", "Stepper", "Progress through a multi-step flow.", "Navigation", [D(StepperSection.Build, "Stepper")]),
        new("switch", "Switch", "Toggle between on and off.", "Forms", [D(SwitchSection.Build, "Switch")]),
        new("table", "Table", "Tables, and a sortable, virtualized data table with resizable, pinned and movable columns, editable in place, by row or in a dialog or drawer form.", "Display", [D(TableSection.Build, "Table"), D(DataTableSection.Build, "DataTable"), D(DataTableEditSection.Build, "DataTableEdit")]),
        new("theme-presets", "Theme Presets", "Switch between Nova and the calmer Nova Calm.", "Utilities", [D(PresetSwitcherSection.Build, "PresetSwitcher")]),
        new("thinking", "Thinking", "A thinking indicator, folded reasoning and streaming text.", "AI", [D(ThinkingSection.Build, "Thinking")]),
        new("timeline", "Timeline", "An activity feed of events.", "Display", [D(TimelineSection.Build, "Timeline")]),
        new("toc", "Table of Contents", "An on-this-page navigation rail.", "Navigation", [D(TableOfContentsSection.Build, "TableOfContents")]),
        new("tabs", "Tabs", "Layered sections shown one at a time.", "Navigation", [D(TabsSection.Build, "Tabs")]),
        new("theme-switcher", "Theme Switcher", "Light, dark, and system mode pickers.", "Utilities", [D(ThemeSwitcherSection.Build, "ThemeSwitcher")]),
        new("toast", "Toast", "Imperative notification toasts.", "Feedback", [D(ToastSection.Build, "Toast")]),
        new("toggle", "Toggle", "A two-state button.", "Forms", [D(ToggleSection.Build, "Toggle")]),
        new("toggle-group", "Toggle Group", "A set of toggle buttons.", "Forms", [D(ToggleGroupSection.Build, "ToggleGroup")]),
        new("tool-call", "Tool Call", "An agent's tool call as a row that opens, and an approval prompt.", "AI", [D(ToolCallSection.Build, "ToolCall")]),
        new("toolbar", "Toolbar", "Grouped controls in one tab stop.", "Forms", [D(ToolbarSection.Build, "Toolbar")]),
        new("tooltip", "Tooltip", "A popup label on hover or focus.", "Overlays", [D(TooltipSection.Build, "Tooltip")]),
        new("trace", "Trace", "The steps an agent takes, as rows that expand.", "AI", [D(TraceSection.Build, "Trace")]),
        new("tree", "Tree", "A hierarchical tree view with drag and drop.", "Display", [D(TreeSection.Build, "Tree")]),
        new("virtualizer", "Virtualizer", "Render only the items in view.", "Display", [D(VirtualizerSection.Build, "Virtualizer")]),
    ];

    /// <summary>How many BlaizioNw components have a page (the links to a family kit's demos, such as Pawtrace's, are not counted).</summary>
    public static int ComponentCount => Array.FindAll(All, e => e.Kit is null).Length;

    public static Entry? Find(string slug) => Array.Find(All, e => e.Slug == slug);
}
