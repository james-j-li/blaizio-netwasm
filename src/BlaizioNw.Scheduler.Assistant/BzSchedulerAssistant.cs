using System.Runtime.CompilerServices;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Browser;
using NetWasm.UI.Reactive;
using Scheduling.Assistant;
using Scheduling.Calendar;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>How the assistant panel answers, where it previews, and how it opens.</summary>
public sealed class SchedulerAssistantOptions
{
    /// <summary>
    /// A model of the host's own (null: questions are read by rule, with <see cref="QuickAsk"/>, and no model is involved).
    /// Give it the tools (<see cref="BzSchedulerAssistant.Tools"/>: <c>DescribeJson()</c>) and run its calls through
    /// <c>Call</c> or <c>Invoke</c>; every change it proposes waits for the person's Accept.
    /// </summary>
    public ChatResponder? Responder
    {
        get { _ = Revision.Value; return _responder; }
        set { _responder = value; Revision.Value = Revision.Peek() + 1; }
    }

    private ChatResponder? _responder;
    private Func<string>? _footer;

    /// <summary>The responder, read without subscribing.</summary>
    internal ChatResponder? ResponderNow => _responder;

    /// <summary>Rises when <see cref="Responder"/> or <see cref="Footer"/> change, so the panel shows the change.</summary>
    internal NetWasm.UI.Reactive.Signal<int> Revision { get; } = new(0);

    /// <summary>The assistant's own options (its clock, notes, <c>CanEdit</c>, hooks).</summary>
    public AssistantOptions? Assistant { get; init; }

    /// <summary>The calendar on screen, or null while the timeline shows: proposals are previewed there (<c>calendar.Preview</c>).</summary>
    public Func<CalendarModel?>? Calendar { get; init; }

    /// <summary>The ready questions to offer; null: <see cref="QuickAsk.Suggestions(ScheduleAssistant, QuickAskWords?)"/> (the schedule's own names).</summary>
    public IReadOnlyList<string>? Suggestions { get; init; }

    /// <summary>QuickAsk's phrasings (another language's, or more of your own); null: the timeline's language, else English.</summary>
    public QuickAskWords? Words { get; init; }

    /// <summary>Open on a wide screen when the page loads.</summary>
    public bool StartOpen { get; init; }

    /// <summary>The panel's width on a wide screen (px) until the person drags it; it is kept under <see cref="StorageKey"/>.</summary>
    public double Width { get; init; } = 400;

    /// <summary>Where the width the person chose is kept (localStorage); null: not kept.</summary>
    public string? StorageKey { get; init; } = "bz-scheduler-assistant-width";

    /// <summary>The keyboard shortcut (Ctrl+/ or ⌘/) toggles the panel.</summary>
    public bool Shortcut { get; init; } = true;

    /// <summary>The small line under the prompt; null: whether rules or a model answer, in the timeline's language.</summary>
    public Func<string>? Footer
    {
        get { _ = Revision.Value; return _footer; }
        set { _footer = value; Revision.Value = Revision.Peek() + 1; }
    }
}

/// <summary>Adds the assistant to the chrome.</summary>
public static class SchedulerAssistantChrome
{
    /// <summary>The Ask button in the toolbar, the panel beside the chart (a bottom sheet on a phone) and its shortcut.</summary>
    public static BzSchedulerAssistant UseAssistant(this BzSchedulerChrome chrome, SchedulerAssistantOptions? options = null) =>
        chrome.Use(new BzSchedulerAssistant(options ?? new SchedulerAssistantOptions()));
}

/// <summary>
/// "Ask the schedule": a toolbar button (and Ctrl+/) that opens a panel beside the chart on a wide screen (it can be
/// resized, and keeps its width) or a bottom sheet on a phone. The panel is a conversation built from BlaizioNw.Ui's chat
/// parts: a prompt with ready questions from the schedule's own names, an answer per question drawn as a card (events,
/// free time, load, conflicts, the critical path, what changed, why), the tool each answer ran, and proposals to accept or
/// reject while their ghosts show on the chart. With no <see cref="SchedulerAssistantOptions.Responder"/> it reads the
/// questions by rule (<see cref="QuickAsk"/>): no model, no network.
/// </summary>
public sealed class BzSchedulerAssistant : SchedulerChromePart
{
    private const double MinWidth = 300;
    private const double MaxWidth = 720;
    // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
    private static readonly RenderLocal<int[]> s_instances = new(() => new int[1]);

    private readonly SchedulerAssistantOptions _options;
    private readonly string _key = "assistant-" + (++s_instances.Value[0]).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private readonly Signal<bool> _sheet = new(false);
    private readonly Signal<string> _input = new("");
    private readonly Signal<string> _said = new("");
    private readonly Signal<double> _width;
    private readonly List<string> _history = [];
    private int _historyAt = -1;
    private (string Tool, string Args)? _direct;
    private SchedulerAssistantTools? _tools;
    private TimelineModel? _model;
    private BzPromptInput? _prompt;
    private Element? _button;
    private IReadOnlyList<string>? _suggestions;
    private bool _bound;

    public BzSchedulerAssistant(SchedulerAssistantOptions options)
    {
        _options = options;
        _width = new Signal<double>(options.Width);
        // Beside the chart on a wide screen only: a phone opens the sheet from the Ask button. Which screen this
        // is, is read on mount (WrapView): a prerendered or server-rendered page cannot know it, and the first
        // render must match that page.
        Open = new Signal<bool>(options.StartOpen);
        Session = new ChatSession(Respond);
    }

    /// <summary>Whether the panel is open beside the chart (a wide screen).</summary>
    public Signal<bool> Open { get; }

    /// <summary>The conversation (its messages, Busy, Clear).</summary>
    public ChatSession Session { get; }

    /// <summary>The ids "Show only these" keeps on the chart, or null (every event shows).</summary>
    public Signal<IReadOnlyList<int>?> OnlyThese { get; } = new(null);

    /// <summary>The tools (for a host's model: <c>DescribeJson()</c>, <c>Call</c>, <c>Invoke</c>), made with the timeline.</summary>
    public SchedulerAssistantTools Tools => _tools ?? throw new InvalidOperationException("The assistant's tools are made with the timeline: render the chrome's toolbar or view first.");

    /// <summary>Whether a panel or sheet is open.</summary>
    public bool IsOpen => Open.Peek() || _sheet.Peek();

    /// <summary>Opens the panel (the sheet on a phone) and puts the focus in the prompt.</summary>
    public void Show()
    {
        if (SchedulerSurface.UseSheet())
        {
            _sheet.Value = true;
            return;
        }

        Open.Value = true;
        Timers.After(60, () => _prompt?.Focus());
    }

    /// <summary>Closes the panel or sheet and gives the focus back to the Ask button.</summary>
    public void Hide()
    {
        var was = IsOpen;
        Open.Value = false;
        _sheet.Value = false;
        if (was)
        {
            Timers.After(30, () => _button?.Focus());
        }
    }

    /// <summary>Opens or closes it.</summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    /// <summary>Asks a question as if typed (opens the panel first).</summary>
    public void Ask(string text)
    {
        if (!IsOpen)
        {
            Show();
        }

        Send(text);
    }

    private SchedulerAssistantTools ToolsFor(TimelineModel m)
    {
        _model = m;
        if (_tools is null)
        {
            _tools = new SchedulerAssistantTools(m, _options.Assistant, _options.Calendar);
            _tools.ProposalShown += card => card.Answered = Answered;
        }

        return _tools;
    }

    public override SchedulerToolbarItem? ToolbarItem(TimelineModel m)
    {
        ToolsFor(m);
        Bind();
        var button = new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            OnClick = Toggle,
            Attributes =
            [
                Class("bz-assist-ask"),
                Attr("data-scheduler", "ask"),
                Attr("aria-expanded", () => Open.Value || _sheet.Value ? "true" : "false"),
                _options.Shortcut ? Attr("aria-keyshortcuts", "Control+Slash") : Spread(),
                Attr("title", () => m.T(ChromeText.AskTitle) + (_options.Shortcut ? " (Ctrl+/)" : "")),
                Attr("aria-label", () => m.T(ChromeText.AskTitle)),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzGlyphs.Sparkles },
                Span(Class("bz-assist-ask-label"), Text(() => m.T(ChromeText.Ask))),
            }),
        }.Render();
        _button = button as Element;
        return new SchedulerToolbarItem(button);
    }

    public override Node WrapView(TimelineModel m, Node timeline)
    {
        ToolsFor(m);
        if (_options.StartOpen)
        {
            OnMount(() =>
            {
                if (SchedulerSurface.UseSheet())
                {
                    Open.Value = false;
                }
            });
        }

        return Div(
            Class("bz-assist-wrap"),
            Attr("data-open", () => Open.Value ? "true" : "false"),
            // "Showing only n events · Show all", over the chart while the filter is on (with the panel closed too).
            Div(Class("bz-assist-stage"), FilterChip(m, "strip"), timeline),
            When(() => Open.Value, () => Panel(m, sheet: false)));
    }

    public override Node? Overlay(TimelineModel m)
    {
        ToolsFor(m);
        return new BzSchedulerSheet
        {
            Open = _sheet,
            Model = m,
            Part = "assistant-sheet",
            Attributes = [Class("bz-assist-sheet")],
            Title = new Slot(() => Text(() => m.T(ChromeText.AskTitle))),
            ChildContent = new Slot(() => Panel(m, sheet: true)),
        }.Render();
    }

    // ---- the shortcut ----------------------------------------------------------------------------------------------------

    private void Bind()
    {
        if (_bound || !_options.Shortcut)
        {
            return;
        }

        _bound = true;
        try
        {
            AssistantPanelJs.Bind(_key, what =>
            {
                if (what == "toggle")
                {
                    Toggle();
                }
            });
        }
        catch (Exception)
        {
            // Not in a browser (a test, a prerender).
            _bound = false;
        }
    }

    // ---- the panel -------------------------------------------------------------------------------------------------------

    private Node Panel(TimelineModel m, bool sheet)
    {
        var tools = ToolsFor(m);
        _suggestions ??= _options.Suggestions ?? QuickAsk.Suggestions(tools.Assistant, _options.Words);
        if (!sheet && _options.StorageKey is { } storage)
        {
            try
            {
                var kept = AssistantPanelJs.StoredWidth(storage);
                if (kept > 0)
                {
                    _width.Value = Math.Clamp(kept, MinWidth, MaxWidth);
                }
            }
            catch (Exception)
            {
                // Not in a browser.
            }
        }

        var titleId = "bz-assist-title-" + _key;
        _prompt = new BzPromptInput
        {
            Value = _input,
            AllowAttachments = false,
            Busy = new Prop<bool>(() => Session.Busy.Value),
            Placeholder = m.T(ChromeText.AskPlaceholder),
            AriaLabel = m.T(ChromeText.AskPlaceholder),
            SendLabel = m.T(ChromeText.AskSend),
            StopLabel = m.T(ChromeText.AskStop),
            MaxRows = 5,
            OnSubmit = p => Send(p.Text),
            OnStop = Session.Stop,
            Attributes = [Attr("data-scheduler", "ask-input")],
        };

        return Div(
            Class(sheet ? "bz-assist bz-assist-in-sheet" : "bz-assist bz-assist-side"),
            Attr("data-scheduler", "assistant-panel"),
            sheet ? Spread() : Attr("role", "complementary"),
            sheet ? Spread() : Attr("aria-labelledby", titleId),
            m.Dir(),
            m.Lang(),
            sheet ? Spread() : Style(() => "--bz-assist-w:" + Math.Round(_width.Value).ToString(System.Globalization.CultureInfo.InvariantCulture) + "px"),
            OnKeyDown(e =>
            {
                if (e.Key == "Escape" && !sheet)
                {
                    Hide();
                }
            }),
            sheet ? Spread() : ResizeHandle(m),
            sheet ? Spread() : Header(m, titleId),
            sheet ? Div(Class("bz-assist-sheet-actions"), ClearButton(m)) : Spread(),
            FilterChip(m, "panel"),
            Div(Class("bz-assist-body"), Attr("data-scheduler", "ask-transcript"),
                When(() => Session.Messages.Value.Count == 0, () => Welcome(m), () => Transcript(m))),
            // What the last answer said, for a screen reader (the cards are read on demand).
            Div(Class("bz-assist-sr"), Attr("role", "status"), Attr("aria-live", "polite"), Attr("data-scheduler", "ask-live"), Text(() => _said.Value)),
            Div(Class("bz-assist-composer"),
                When(() => Session.Messages.Value.Count > 0, () => Chips(m, _suggestions, "ask-chips-row")),
                Div(Class("bz-assist-prompt"), OnKeyDown(e => History(e.Key)), _prompt),
                P(Class("bz-assist-footer"), Attr("data-scheduler", "ask-footer"), Text(() => FooterText(m)))));
    }

    private string FooterText(TimelineModel m) =>
        _options.Footer?.Invoke() ?? m.T(_options.Responder is null ? ChromeText.AskRules : ChromeText.AskModel);

    private Node Header(TimelineModel m, string titleId) => Div(
        Class("bz-assist-header"),
        new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Class("bz-assist-header-icon"), Attr("aria-hidden", "true")] },
        H2(Id(titleId), Class("bz-assist-title"), Text(() => m.T(ChromeText.AskTitle))),
        Div(Class("bz-assist-header-actions"),
            ClearButton(m),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                OnClick = Hide,
                Attributes = [Attr("data-scheduler", "ask-close"), Attr("aria-label", () => m.T(ChromeText.Close)), Attr("title", () => m.T(ChromeText.Close))],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.X }),
            }));

    private Node ClearButton(TimelineModel m) => new BzButton
    {
        Variant = ButtonVariant.Ghost,
        Size = ButtonSize.IconSm,
        Disabled = new Prop<bool>(() => Session.Messages.Value.Count == 0 || Session.Busy.Value),
        OnClick = () =>
        {
            Session.Clear();
            _said.Value = "";
            ClearFilter(m);
            if (ProposalPreview.Current is { } p)
            {
                p.Reject();
            }

            Timers.After(30, () => _prompt?.Focus());
        },
        Attributes = [Class("bz-assist-clear"), Attr("data-scheduler", "ask-clear"), Attr("aria-label", () => m.T(ChromeText.AskClear)), Attr("title", () => m.T(ChromeText.AskClear))],
        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Trash }),
    }.Render();

    private Node ResizeHandle(TimelineModel m)
    {
        var storage = _options.StorageKey;
        return Div(
            Class("bz-assist-resize"),
            Attr("data-scheduler", "ask-resize"),
            Attr("role", "separator"),
            Attr("tabindex", "0"),
            Attr("aria-orientation", "vertical"),
            Attr("aria-label", () => m.T(ChromeText.AskResize)),
            Attr("aria-valuemin", ((int)MinWidth).ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("aria-valuemax", ((int)MaxWidth).ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Attr("aria-valuenow", () => Math.Round(_width.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new Hook
            {
                Mounted = e =>
                {
                    using var js = BrowserDom.GetHandle(e);
                    AssistantPanelJs.Resizer(js, storage ?? "", MinWidth, MaxWidth, what =>
                    {
                        if (what.StartsWith("width:", StringComparison.Ordinal)
                            && double.TryParse(what.AsSpan(6), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w))
                        {
                            _width.Value = w;
                        }
                    });
                },
            });
    }

    private Node Welcome(TimelineModel m) => Div(
        Class("bz-assist-welcome"),
        Attr("data-scheduler", "ask-welcome"),
        Div(Class("bz-assist-welcome-icon"), new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Attr("aria-hidden", "true")] }),
        P(Class("bz-assist-welcome-text"), Text(() => m.T(ChromeText.AskIntro))),
        _options.Responder is null && !m.Locale.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase)
            ? P(Class("bz-assist-welcome-note"), Attr("data-scheduler", "ask-english"), Text(() => m.T(ChromeText.AskEnglishOnly)))
            : Spread(),
        Chips(m, _suggestions ?? [], "ask-chips", wrap: true));

    private Node Chips(TimelineModel m, IReadOnlyList<string>? items, string part, bool wrap = false) =>
        items is not { Count: > 0 }
            ? Div(Class("contents"))
            : Div(
                Class(wrap ? "bz-assist-chips bz-assist-chips-wrap" : "bz-assist-chips"),
                Attr("data-scheduler", part),
                Attr("role", "group"),
                Attr("aria-label", () => m.T(ChromeText.AskSuggestions)),
                Spread(items.Select(s => (Content)new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Disabled = new Prop<bool>(() => Session.Busy.Value),
                    OnClick = () => Send(s),
                    Attributes = [Class("bz-assist-chip"), Attr("data-scheduler", "ask-chip"), Attr("title", s)],
                    ChildContent = new Slot(() => Span(Class("bz-assist-chip-text"), s)),
                }).ToArray()));

    private Node Transcript(TimelineModel m) => new BzMessageScroller
    {
        Attributes = [Class("bz-assist-scroller")],
        ChildContent = new Slot(() => new Content[]
        {
            new BzMessageScrollerViewport
            {
                Attributes = [Attr("aria-label", () => m.T(ChromeText.AskPanelLabel))],
                ChildContent = new Slot(() => new BzMessageScrollerContent
                {
                    Attributes = [Class("bz-assist-messages")],
                    ChildContent = new Slot(() => Each(() => Session.Messages.Value.Where(x => x.Role != ChatRole.System).ToArray(), x => x.Id, x => Row(m, x))),
                }),
            },
            new BzMessageScrollerButton(),
        }),
    }.Render();

    private Node Row(TimelineModel m, ChatMessage message) => new BzMessageScrollerItem
    {
        MessageId = message.Id,
        ScrollAnchor = message.Role == ChatRole.User,
        ChildContent = new Slot(() => message.Role == ChatRole.User ? Question(message) : Reply(m, message)),
    }.Render();

    private static Node Question(ChatMessage message) => new BzMessage
    {
        Align = MessageAlign.End,
        Attributes = [Attr("data-role", "user")],
        ChildContent = new Slot(() => new BzMessageContent
        {
            ChildContent = new Slot(() => new BzBubble
            {
                Variant = BubbleVariant.Secondary,
                Align = BubbleAlign.End,
                ChildContent = new Slot(() => new BzBubbleContent
                {
                    ChildContent = new Slot(() => Div(Class("bz-assist-question"), Text(() => message.Text.Value))),
                }),
            }),
        }),
    }.Render();

    private Node Reply(TimelineModel m, ChatMessage message) => new BzMessage
    {
        Attributes = [Attr("data-role", "assistant"), Attr("data-state", () => message.State.Value.ToString().ToLowerInvariant())],
        ChildContent = new Slot(() => new BzMessageContent
        {
            Attributes = [Class("bz-assist-reply")],
            ChildContent = new Slot(() => new Content[]
            {
                Each(() => message.Parts.Value, p => p.Id, p => Part(m, message, p)),
                When(
                    () => message.State.Value == ChatMessageState.Pending || (message.Status.Value is { Length: > 0 } && message.State.Value == ChatMessageState.Streaming),
                    () => new BzThinking { Label = new Prop<string>(() => message.Status.Value is { Length: > 0 } s ? s : m.T(ChromeText.AskThinking)), Attributes = [Attr("data-scheduler", "ask-thinking")] }.Render()),
                When(() => message.State.Value == ChatMessageState.Error, () => Div(
                    Class("bz-assist-error"),
                    Attr("role", "alert"),
                    Text(() => message.Error.Value ?? m.T(ChromeText.AskFailed)))),
            }),
        }),
    }.Render();

    private Node Part(TimelineModel m, ChatMessage message, ChatPart part) => part switch
    {
        TextPart text => Div(
            Class("bz-assist-text"),
            Attr("data-scheduler", "ask-text"),
            new BzStreamingText
            {
                Text = new Prop<string>(() => text.Text.Value),
                Streaming = new Prop<bool>(() => message.State.Value == ChatMessageState.Streaming && message.Parts.Value is { Count: > 0 } parts && ReferenceEquals(parts[^1], text)),
            }),
        ReasoningPart reasoning => new BzReasoning
        {
            Label = new Prop<string>(() => m.T(ChromeText.AskThinking)),
            Text = new Prop<string>(() => reasoning.Text.Value),
            Attributes = [Attr("data-scheduler", "ask-reasoning")],
        }.Render(),
        ToolCallPart tool => new BzToolCall
        {
            Part = tool,
            RunningLabel = m.T(ChromeText.AskRunning),
            DoneLabel = m.T(ChromeText.Done),
            ErrorLabel = m.T(ChromeText.AskFailed),
            ArgumentsLabel = m.T(ChromeText.AskArguments),
            ResultLabel = m.T(ChromeText.AskResult),
            AwaitingApprovalLabel = m.T(ChromeText.AskWaitingForYou),
            Attributes = [Attr("data-scheduler", "ask-tool")],
        }.Render(),
        ViewPart { Spec: SchedulerAnswerCard card } => SchedulerAnswerCards.Render(m, this, card),
        ApprovalPart approval => new BzApproval
        {
            Part = approval,
            ApproveLabel = m.T(ChromeText.AskAccept),
            RejectLabel = m.T(ChromeText.AskReject),
            ApprovedLabel = m.T(ChromeText.AskAccepted),
            RejectedLabel = m.T(ChromeText.AskRejected),
            CancelledLabel = m.T(ChromeText.AskDropped),
            OnAnswer = yes => _ = yes ? Session.Approve(approval.ApprovalId) : Session.Reject(approval.ApprovalId),
        }.Render(),
        _ => Div(Class("contents")),
    };

    // ---- "Show only these" -----------------------------------------------------------------------------------------------

    /// <summary>Shows only <paramref name="ids"/> on the chart (the others hidden), with a chip to show all again.</summary>
    public void ShowOnly(IReadOnlyList<int> ids)
    {
        if (_model is not { } m || ids.Count == 0)
        {
            return;
        }

        var keep = new HashSet<int>(ids);
        OnlyThese.Value = ids;
        m.EventFilter.Value = e => keep.Contains(e.Id);
    }

    private void ClearFilter(TimelineModel m)
    {
        if (OnlyThese.Peek() is null)
        {
            return;
        }

        OnlyThese.Value = null;
        m.EventFilter.Value = null;
    }

    private Node FilterChip(TimelineModel m, string where) => Div(
        Class("bz-assist-filter"),
        Attr("data-scheduler", "ask-filter-" + where),
        Attr("hidden", () => OnlyThese.Value is null ? "" : null),
        m.Dir(),
        new BzBadge
        {
            Variant = BadgeVariant.Secondary,
            Attributes = [Class("bz-assist-filter-badge")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Attr("aria-hidden", "true")] },
                Span(Text(() => m.F(ChromeText.AskShowingOnly, Int(OnlyThese.Value?.Count ?? 0)))),
            }),
        },
        new BzButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ButtonSize.Xs,
            OnClick = () => ClearFilter(m),
            Attributes = [Class("bz-assist-filter-clear"), Attr("data-scheduler", "ask-show-all")],
            ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.X }, Span(Text(() => m.T(ChromeText.AskShowAll))) }),
        });

    // ---- sending, history ------------------------------------------------------------------------------------------------

    private void Send(string text)
    {
        var t = text.Trim();
        if (t.Length == 0 || Session.Busy.Value)
        {
            return;
        }

        if (_history.Count == 0 || _history[^1] != t)
        {
            _history.Add(t);
        }

        _historyAt = -1;
        _input.Value = "";
        _ = Session.SendAsync(t);
    }

    /// <summary>Runs one tool call from a card's button (Use this slot, Propose a fix), as a new turn of the conversation.</summary>
    internal void Run(string label, string tool, string arguments)
    {
        if (Session.Busy.Value)
        {
            return;
        }

        _direct = (tool, arguments);
        _ = Session.SendAsync(label);
    }

    // Up and down in an empty prompt (or one showing an earlier question) walk the questions asked.
    private void History(string key)
    {
        if (_history.Count == 0 || (key != "ArrowUp" && key != "ArrowDown"))
        {
            return;
        }

        var shown = _input.Peek();
        if (shown.Length > 0 && (_historyAt < 0 || _history[_historyAt] != shown))
        {
            return;
        }

        if (key == "ArrowUp")
        {
            _historyAt = _historyAt < 0 ? _history.Count - 1 : Math.Max(0, _historyAt - 1);
            _input.Value = _history[_historyAt];
        }
        else if (_historyAt >= 0)
        {
            _historyAt++;
            if (_historyAt >= _history.Count)
            {
                _historyAt = -1;
                _input.Value = "";
            }
            else
            {
                _input.Value = _history[_historyAt];
            }
        }
    }

    // ---- answering -------------------------------------------------------------------------------------------------------

    private async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var m = _model ?? throw new InvalidOperationException("The assistant has no timeline yet.");
        var tools = ToolsFor(m);
        var direct = _direct;
        _direct = null;
        var target = m.Selected.Peek();
        if (direct is { } call)
        {
            await foreach (var u in tools.Call(call.Tool, call.Args, null, ct))
            {
                yield return Stamp(u, target);
            }

            Said(tools);
            yield break;
        }

        if (_options.ResponderNow is { } model)
        {
            await foreach (var u in model(request, ct))
            {
                yield return Stamp(u, target);
            }

            Said(tools);
            yield break;
        }

        var text = request.Prompt?.Content ?? "";
        var read = QuickAsk.Parse(text, tools.Assistant, _options.Words);
        if (!read.Understood)
        {
            var english = m.Locale.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
            var say = english && read.Message is { Length: > 0 } message ? message : m.T(ChromeText.AskNotUnderstood);
            _said.Value = say;
            yield return say;
            var ideas = read.Suggestions.Count > 0 ? read.Suggestions : _suggestions ?? [];
            yield return ChatUpdate.View(SchedulerAnswerCard.ViewKind, new SchedulerAnswerCard(SchedulerAnswer.FromTool("quick_ask", "{\"summary\":\"\"}")) { Suggestions = ideas });
            yield break;
        }

        await foreach (var u in tools.Call(read.Tool!, read.Arguments, null, ct))
        {
            yield return Stamp(u, target);
        }

        Said(tools);
    }

    // The event in context when the question was asked goes with each card (free slots offer "Use this slot" for it).
    private static ChatUpdate Stamp(ChatUpdate update, int? target)
    {
        if (target is int id && update.Event is ChatViewShown { Spec: SchedulerAnswerCard card } shown && card.Target is null && card is not SchedulerProposalCard)
        {
            return ChatUpdate.View(shown.ViewKind, new SchedulerAnswerCard(card.Answer) { Target = id, Suggestions = card.Suggestions }, shown.Title);
        }

        return update;
    }

    private void Said(SchedulerAssistantTools tools)
    {
        if (tools.LastStep?.Answer.Summary is { Length: > 0 } s)
        {
            _said.Value = s;
        }
    }

    private void Answered(SchedulerProposalCard card, bool accepted)
    {
        if (!accepted || _model is not { } m || Chrome?.ToastsOrNull is not { } toasts)
        {
            return;
        }

        var label = m.History.NextUndo;
        toasts.Show(m.F(ChromeText.AskApplied, card.Proposal.Label.Length > 0 ? card.Proposal.Label : card.Proposal.Summary), new ToastOptions
        {
            Duration = TimeSpan.FromSeconds(8),
            Action = new ToastAction(m.T(ChromeText.Undo), () =>
            {
                // That change, and nothing after it.
                if (ReferenceEquals(m.History.NextUndo, label) && !m.ReadOnly.Peek())
                {
                    m.Undo();
                }
            }),
        });
    }

    internal static string Int(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Calls <see cref="Mounted"/> with its own (hidden) element once it is on the page.</summary>
    internal sealed class Hook : Component
    {
        public Action<Element> Mounted { get; set; } = _ => { };

        protected override Node Build()
        {
            var marker = Span(Attr("hidden", ""), Attr("data-bz-hook", ""));
            var mounted = Mounted;
            OnMount(() =>
            {
                try
                {
                    mounted((Element)marker);
                }
                catch (InvalidOperationException)
                {
                    // Not in a browser.
                }
            });
            return marker;
        }
    }
}
