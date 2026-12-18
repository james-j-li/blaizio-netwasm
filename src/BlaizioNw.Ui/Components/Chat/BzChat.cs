// New here (not in upstream Blaizio): a chat panel assembled from the ported conversation parts
// (MessageScroller, Message, Bubble, Attachment) and the AI building blocks (BzPromptInput,
// BzThinking, BzReasoning, BzStreamingText). It renders a ChatSession; the session talks to the model.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>Where <see cref="BzChat"/> offers its <see cref="BzChat.Suggestions"/>.</summary>
public enum ChatSuggestionsMode
{
    /// <summary>On the welcome screen only, while the transcript is empty (the default).</summary>
    Welcome,

    /// <summary>
    /// On the welcome screen, then, once the conversation has started, as a compact row of chips above
    /// the prompt box that scrolls sideways. The chips are disabled while a reply is being written.
    /// </summary>
    Keep,
}

/// <summary>
/// A complete chat panel for a <see cref="ChatSession"/>: an optional header, the transcript (opens at
/// the newest message and follows a streaming reply while the reader is at the bottom), a welcome
/// screen with suggested prompts while it is empty, and a <see cref="BzPromptInput"/>. A pending
/// reply shows <see cref="BzThinking"/>, a streaming one <see cref="BzStreamingText"/>, a finished one
/// Copy, and a failed one its error and Retry. Give it a height (a class such as <c>h-[32rem]</c>, or a
/// flex parent). For full control, build your own from the same parts and a session.
/// </summary>
public sealed class BzChat : Component
{
    private BzMessageScroller? _scroller;
    private BzPromptInput? _input;

    /// <summary>The conversation to show and drive. Required.</summary>
    public ChatSession? Session { get; set; }

    /// <summary>A band above the transcript: a title, a model picker, a New chat button.</summary>
    public Slot? Header { get; set; }

    /// <summary>Shown while the transcript is empty, above the <see cref="Suggestions"/>. Defaults to a short greeting.</summary>
    public Slot? Empty { get; set; }

    /// <summary>Prompts offered while the transcript is empty; a press sends one.</summary>
    public IReadOnlyList<string>? Suggestions { get; set; }

    /// <summary>
    /// Where the <see cref="Suggestions"/> show. Defaults to <see cref="ChatSuggestionsMode.Welcome"/>;
    /// <see cref="ChatSuggestionsMode.Keep"/> keeps them reachable above the prompt box after the first message.
    /// </summary>
    public ChatSuggestionsMode SuggestionsMode { get; set; }

    /// <summary>
    /// A band between the transcript and the prompt box, in the prompt's column: a notice, a context
    /// chip, quick actions. Shown on the welcome screen too.
    /// </summary>
    public Slot? AbovePrompt { get; set; }

    /// <summary>
    /// Renders a reply's text in place of the default <see cref="BzStreamingText"/>: Markdown, code,
    /// citations. Read <see cref="ChatMessage.Text"/> inside a lambda so it updates while it streams.
    /// </summary>
    public Slot<ChatMessage>? ReplyContent { get; set; }

    /// <summary>Extra actions under a finished reply, after Copy: feedback buttons, Share.</summary>
    public Slot<ChatMessage>? ReplyActions { get; set; }

    /// <summary>The bubble look of the person's messages. Defaults to <see cref="BubbleVariant.Secondary"/>.</summary>
    public BubbleVariant UserVariant { get; set; } = BubbleVariant.Secondary;

    /// <summary>The bubble look of replies. Defaults to <see cref="BubbleVariant.Ghost"/> (full width, no frame).</summary>
    public BubbleVariant AssistantVariant { get; set; } = BubbleVariant.Ghost;

    public string Placeholder { get; set; } = "Ask anything";

    /// <summary>Accessible name of the transcript. Defaults to "Conversation".</summary>
    public string AriaLabel { get; set; } = "Conversation";

    /// <summary>The thinking indicator's text while no status has arrived. Defaults to "Thinking".</summary>
    public string ThinkingLabel { get; set; } = "Thinking";

    /// <summary>
    /// The chat's words (greeting, Retry, tool call and approval states, run summary, prompt buttons). Defaults to
    /// <see cref="ChatLabels.English"/>. <see cref="Placeholder"/>, <see cref="AriaLabel"/> and <see cref="ThinkingLabel"/> stay their own.
    /// </summary>
    public ChatLabels Labels { get; set; } = ChatLabels.English;

    /// <summary>Show the prompt's attach button. Defaults to true.</summary>
    public bool AllowAttachments { get; set; } = true;

    /// <summary>Native <c>accept</c> list for attachments.</summary>
    public string? Accept { get; set; }

    public long? MaxFileSize { get; set; }

    public int? MaxFiles { get; set; }

    /// <summary>Your controls in the prompt's toolbar.</summary>
    public Slot? Toolbar { get; set; }

    /// <summary>
    /// How much of each reply's <see cref="ChatRun"/> to show under it. Defaults to
    /// <see cref="ChatUsageDetail.None"/>; <see cref="ChatUsageDetail.Summary"/> adds a quiet line of
    /// tokens, duration, tool calls and cost.
    /// </summary>
    public ChatUsageDetail UsageDetail { get; set; }

    /// <summary>The app's price list, for the cost in the run summary. Without it no cost shows.</summary>
    public ChatPricing? Pricing { get; set; }

    /// <summary>
    /// Called with the reply when its run summary is pressed, in <see cref="ChatUsageDetail.Full"/>:
    /// open your run inspector. In <see cref="ChatUsageDetail.Summary"/> the line is not a button.
    /// </summary>
    public Action<ChatMessage>? OnRunOpen { get; set; }

    /// <summary>The renderers for the views replies show (<see cref="ChatUpdate.View"/>). Defaults to <see cref="ChatViews.Default"/>.</summary>
    public ChatViews? Views { get; set; }

    /// <summary>Focus the prompt when the panel appears.</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Focuses the prompt.</summary>
    public void Focus() => _input?.Focus();

    /// <summary>Smooth-scrolls to the newest message.</summary>
    public void ScrollToEnd() => _scroller?.ScrollToEnd();

    internal const string BaseClasses = "bz-chat flex size-full min-h-0 min-w-0 flex-col";

    protected override Node Build()
    {
        var session = Session ?? throw new InvalidOperationException("BzChat needs a Session.");
        var (replyContent, replyActions, empty, suggestions) = (ReplyContent, ReplyActions, Empty, Suggestions);
        var (keepSuggestions, abovePrompt) = (SuggestionsMode == ChatSuggestionsMode.Keep, AbovePrompt);
        var (userVariant, assistantVariant, thinkingLabel) = (UserVariant, AssistantVariant, ThinkingLabel);
        var (usageDetail, pricing, onRunOpen) = (UsageDetail, Pricing, OnRunOpen);
        var views = Views ?? ChatViews.Default;
        var t = Labels ?? ChatLabels.English;

        Node Attachments(ChatMessage m) => new BzAttachmentGroup
        {
            Attributes = [Attr("data-slot", "chat-attachments"), Class("justify-end")],
            ChildContent = new Slot(() => m.Attachments.Select(a => (Content)new BzAttachment
            {
                Size = AttachmentSize.Sm,
                Attributes = [Attr("data-name", a.Name)],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzAttachmentMedia { ChildContent = new Slot(() => new BzIcon { Icon = a.ContentType.StartsWith("image/", StringComparison.Ordinal) ? BzGlyphs.Photo : BzGlyphs.File }) },
                    new BzAttachmentContent
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzAttachmentTitle { ChildContent = new Slot(() => a.Name) },
                            new BzAttachmentDescription { ChildContent = new Slot(() => ChatFormat.Size(a.Size)) },
                        }),
                    },
                }),
            }).ToArray()),
        }.Render();

        Node UserTurn(ChatMessage m) => new BzMessage
        {
            Align = MessageAlign.End,
            Attributes = [Attr("data-role", "user")],
            ChildContent = new Slot(() => new BzMessageContent
            {
                ChildContent = new Slot(() => new Content[]
                {
                    m.Attachments.Count > 0 ? Attachments(m) : Spread(),
                    m.Text.Peek().Length > 0
                        ? new BzBubble
                        {
                            Variant = userVariant,
                            Align = BubbleAlign.End,
                            ChildContent = new Slot(() => new BzBubbleContent
                            {
                                ChildContent = new Slot(() => Div(Class("whitespace-pre-wrap break-words"), Text(() => m.Text.Value))),
                            }),
                        }
                        : Spread(),
                }),
            }),
        }.Render();

        Node ReplyFooter(ChatMessage m) => new BzMessageFooter
        {
            Attributes = [Class("flex-wrap gap-0.5 text-xs text-muted-foreground")],
            ChildContent = new Slot(() => new Content[]
            {
                // With a run summary, the summary says "Stopped" itself.
                usageDetail != ChatUsageDetail.None && m.Run is not null
                    ? Spread()
                    : When(() => m.State.Value == ChatMessageState.Stopped, () => Span(Attr("data-slot", "chat-stopped"), Class("me-1"), t.Stopped)),
                When(
                    () => m.State.Value is ChatMessageState.Done or ChatMessageState.Stopped && m.Text.Value.Length > 0,
                    () => new BzCodeBlockCopyButton { Value = m.Text.Peek(), AriaLabel = t.CopyReply, Attributes = [Class(TouchIconClasses)] }.Render()),
                // Retry regenerates the last reply, so only the last reply offers it (an older stopped one would replace a newer one).
                When(() => m.State.Value is ChatMessageState.Stopped or ChatMessageState.Error && IsLast(session, m), () => RetryButton(session, t)),
                When(() => m.State.Value == ChatMessageState.Done && replyActions is not null, () => Span(Class("contents"), replyActions!.With(m))),
                usageDetail != ChatUsageDetail.None && m.Run is { } run
                    ? new BzRunSummary
                    {
                        Run = run,
                        Pricing = pricing,
                        ShowModel = usageDetail == ChatUsageDetail.Full,
                        OnOpen = usageDetail == ChatUsageDetail.Full && onRunOpen is not null ? () => onRunOpen(m) : null,
                        OpenLabel = t.RunDetails,
                        StoppedLabel = t.Stopped,
                        GuardrailPassedLabel = t.GuardrailPassed,
                        GuardrailBlockedLabel = t.GuardrailBlocked,
                        GuardrailsLabel = t.Guardrails,
                        Attributes = [Class("ms-auto")],
                    }
                    : Spread(),
            }),
        }.Render();

        Node TextBubble(ChatMessage m, Func<string> text, Func<bool> streaming, ChatMessage slotMessage) => new BzBubble
        {
            Variant = assistantVariant,
            ChildContent = new Slot(() => new BzBubbleContent
            {
                Attributes = assistantVariant == BubbleVariant.Ghost ? [Class("px-0")] : [],
                ChildContent = replyContent is not null
                    ? new Slot(() => replyContent.With(slotMessage))
                    : new Slot(() => new BzStreamingText
                    {
                        Text = new Prop<string>(text),
                        Streaming = new Prop<bool>(streaming),
                    }),
            }),
        }.Render();

        Content Indicator(ChatMessage m) => When(
            () => m.State.Value == ChatMessageState.Pending || (m.Status.Value is not null && m.State.Value == ChatMessageState.Streaming),
            () => new BzThinking { Label = new Prop<string>(() => m.Status.Value ?? thinkingLabel) }.Render());

        // A reply of text and reasoning only: one reasoning fold, the indicator, one text bubble.
        Node PlainBody(ChatMessage m) => Div(
            Class("contents"),
            When(() => m.Thinking.Value.Length > 0, () => new BzReasoning { Label = t.Reasoning, Text = new Prop<string>(() => m.Thinking.Value) }.Render()),
            Indicator(m),
            When(() => m.Text.Value.Length > 0, () => TextBubble(m, () => m.Text.Value, () => m.State.Value == ChatMessageState.Streaming, m)));

        Node Part(ChatMessage m, ChatPart part) => part switch
        {
            TextPart text => Div(Class("contents"), When(() => text.Text.Value.Length > 0, () => TextBubble(
                m,
                () => text.Text.Value,
                () => m.State.Value == ChatMessageState.Streaming && m.Parts.Value is { Count: > 0 } parts && ReferenceEquals(parts[parts.Count - 1], text),
                m.ViewOf(text)))),
            ReasoningPart reasoning => new BzReasoning { Label = t.Reasoning, Text = new Prop<string>(() => reasoning.Text.Value) }.Render(),
            ToolCallPart tool => new BzToolCall
            {
                Part = tool,
                AwaitingApproval = new Prop<bool>(() => Gated(m, tool)),
                AwaitingApprovalLabel = t.ToolAwaitingApproval,
                RunningLabel = t.ToolRunning,
                DoneLabel = t.ToolDone,
                ErrorLabel = t.ToolFailed,
                StoppedLabel = t.ToolStopped,
                StoppedResultLabel = t.ToolStoppedResult,
                SkippedLabel = t.ToolSkipped,
                SkippedResultLabel = t.ToolSkippedResult,
                ArgumentsLabel = t.ToolArguments,
                ResultLabel = t.ToolResult,
                WaitingLabel = t.ToolWaiting,
                NoneLabel = t.ToolNone,
            }.Render(),
            ApprovalPart approval => new BzApproval
            {
                Part = approval,
                ApproveLabel = t.Approve,
                RejectLabel = t.Reject,
                ApprovedLabel = t.Approved,
                RejectedLabel = t.Rejected,
                CancelledLabel = t.NotAnswered,
                OnAnswer = yes => _ = yes ? session.Approve(approval.ApprovalId) : session.Reject(approval.ApprovalId),
            }.Render(),
            ViewPart view => new BzChatView { Part = view, Views = views, ExpandLabel = t.Expand, UnavailableLabel = t.ViewUnavailable }.Render(),
            _ => Div(Class("contents")),
        };

        // A reply with tool calls, approvals or views: every part in order, then the indicator.
        Node RichBody(ChatMessage m) => Div(
            Class("contents"),
            Each(() => m.Parts.Value, p => p.Id, p => Part(m, p)),
            Indicator(m));

        Node AssistantTurn(ChatMessage m) => new BzMessage
        {
            Attributes = [Attr("data-role", "assistant"), Attr("data-state", () => ChatStateName(m.State.Value))],
            ChildContent = new Slot(() => new BzMessageContent
            {
                ChildContent = new Slot(() => new Content[]
                {
                    When(() => IsRich(m), () => RichBody(m), () => PlainBody(m)),
                    When(() => m.State.Value == ChatMessageState.Error, () => new BzBubble
                    {
                        Variant = BubbleVariant.Destructive,
                        Attributes = [Attr("data-slot", "chat-error")],
                        ChildContent = new Slot(() => new BzBubbleContent
                        {
                            Attributes = [Attr("role", "alert")],
                            ChildContent = new Slot(() => Text(() => m.Error.Value ?? t.Error)),
                        }),
                    }.Render()),
                    When(() => m.State.Value is not (ChatMessageState.Pending or ChatMessageState.Streaming), () => ReplyFooter(m)),
                }),
            }),
        }.Render();

        Node Row(ChatMessage m) => new BzMessageScrollerItem
        {
            MessageId = m.Id,
            ScrollAnchor = m.Role == ChatRole.User,
            ChildContent = new Slot(() => m.Role == ChatRole.User ? UserTurn(m) : AssistantTurn(m)),
        }.Render();

        Node Welcome() => Div(
            Attr("data-slot", "chat-empty"),
            Class("flex flex-1 flex-col items-center justify-center gap-4 p-6 text-center"),
            empty is not null
                ? empty
                : Div(Class("flex flex-col items-center gap-2"),
                    new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Class("size-6 text-muted-foreground")] },
                    P(Class("text-sm text-muted-foreground"), t.Greeting)),
            suggestions is { Count: > 0 }
                ? Div(Attr("data-slot", "chat-suggestions"), Class("flex max-w-xl flex-wrap justify-center gap-2"),
                    Spread(suggestions.Select(s => (Content)new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes = [Class("h-auto rounded-full py-1.5 whitespace-normal")],
                        OnClick = () => _ = session.SendAsync(s),
                        ChildContent = new Slot(() => s),
                    }).ToArray()))
                : Spread());

        var ariaLabel = AriaLabel;

        // A new scroller each time the transcript appears (after Clear, it goes back to the welcome).
        Node Transcript() => Div(Attr("data-slot", "chat-transcript"), Class("min-h-0 flex-1"), _scroller = new BzMessageScroller
        {
            ChildContent = new Slot(() => new Content[]
            {
                new BzMessageScrollerViewport
                {
                    Attributes = [Attr("aria-label", ariaLabel)],
                    ChildContent = new Slot(() => new BzMessageScrollerContent
                    {
                        Attributes = [Class("mx-auto w-full max-w-3xl gap-6 p-4")],
                        ChildContent = new Slot(() => Each(() => session.Messages.Value.Where(m => m.Role != ChatRole.System).ToArray(), m => m.Id, Row)),
                    }),
                },
                new BzMessageScrollerButton(),
            }),
        });

        _input = new BzPromptInput
        {
            Placeholder = Placeholder,
            Busy = new Prop<bool>(() => session.Busy.Value),
            OnSubmit = p => _ = session.SendAsync(p),
            OnStop = session.Stop,
            AllowAttachments = AllowAttachments,
            Accept = Accept,
            MaxFileSize = MaxFileSize,
            MaxFiles = MaxFiles,
            Toolbar = Toolbar,
            AutoFocus = AutoFocus,
            SendLabel = t.Send,
            StopLabel = t.Stop,
            AttachLabel = t.Attach,
        };

        return Div(
            Attr("data-slot", "chat"),
            Attr("data-busy", () => session.Busy.Value ? "true" : null),
            Primitive.Splat(Attributes, BaseClasses),
            Header is null ? Spread() : Div(Attr("data-slot", "chat-header"), Class("flex shrink-0 items-center gap-2 border-b px-4 py-2"), Header),
            When(
                () => session.Messages.Value.All(m => m.Role == ChatRole.System),
                Welcome,
                Transcript),
            Div(Attr("data-slot", "chat-composer"), Class("mx-auto w-full min-w-0 max-w-3xl shrink-0 p-3 pt-0"),
                abovePrompt is null ? Spread() : Div(Attr("data-slot", "chat-above-prompt"), Class("mb-2 min-w-0"), abovePrompt),
                keepSuggestions && suggestions is { Count: > 0 }
                    ? When(() => !session.Messages.Value.All(m => m.Role == ChatRole.System), () => SuggestionChips(session, suggestions, t.Suggestions))
                    : Spread(),
                _input));
    }

    // The reply's icon buttons (Copy, Retry): 44px squares on touch screens, unchanged for a mouse.
    internal const string TouchIconClasses = "pointer-coarse:size-11";

    internal const string ChipRowClasses =
        "bz-chat-suggestion-chips mb-2 flex min-w-0 snap-x gap-2 overflow-x-auto overscroll-x-contain " +
        "[scrollbar-width:none] [&::-webkit-scrollbar]:hidden";

    internal const string ChipClasses =
        "max-w-72 shrink-0 snap-start rounded-full font-normal text-muted-foreground hover:text-foreground pointer-coarse:h-11 pointer-coarse:px-4";

    // The suggestions kept after the first message: one row of chips that scrolls sideways.
    private static Node SuggestionChips(ChatSession session, IReadOnlyList<string> suggestions, string label) => Div(
        Attr("data-slot", "chat-suggestion-chips"),
        Attr("role", "group"),
        Attr("aria-label", label),
        Class(ChipRowClasses),
        Spread(suggestions.Select(s => (Content)new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            Disabled = new Prop<bool>(() => session.Busy.Value),
            Attributes = [Class(ChipClasses), Attr("title", s)],
            OnClick = () => _ = session.SendAsync(s),
            ChildContent = new Slot(() => Span(Class("min-w-0 truncate"), s)),
        }).ToArray()));

    private static bool IsLast(ChatSession session, ChatMessage m) =>
        session.Messages.Value is { Count: > 0 } all && ReferenceEquals(all[all.Count - 1], m);

    private static Node RetryButton(ChatSession session, ChatLabels t) => new BzButton
    {
        Variant = ButtonVariant.Ghost,
        Size = ButtonSize.IconXs,
        Attributes = [Attr("aria-label", t.Retry), Attr("title", t.Retry), Attr("data-slot", "chat-retry"), Class(TouchIconClasses)],
        OnClick = () => _ = session.RetryAsync(),
        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Refresh }),
    }.Render();

    // A waiting approval in the reply names this call (ChatUpdate.ApprovalAsked with a call id).
    private static bool Gated(ChatMessage m, ToolCallPart tool)
    {
        foreach (var part in m.Parts.Value)
        {
            if (part is ApprovalPart approval && approval.CallId == tool.CallId && approval.State.Value == ApprovalState.Waiting)
            {
                return true;
            }
        }

        return false;
    }

    // Tool calls, approvals and views draw the reply part by part; text and reasoning alone keep the
    // classic layout.
    internal static bool IsRich(ChatMessage m)
    {
        foreach (var part in m.Parts.Value)
        {
            if (part.Kind is ChatPartKind.ToolCall or ChatPartKind.Approval or ChatPartKind.View)
            {
                return true;
            }
        }

        return false;
    }

    internal static string ChatStateName(ChatMessageState state) => state switch
    {
        ChatMessageState.Pending => "pending",
        ChatMessageState.Streaming => "streaming",
        ChatMessageState.Stopped => "stopped",
        ChatMessageState.Error => "error",
        _ => "done",
    };
}
