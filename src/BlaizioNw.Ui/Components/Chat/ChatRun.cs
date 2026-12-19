// New here (not in upstream Blaizio): what one assistant reply cost and how it went. The session
// stamps the times and records tool and approval steps itself; the responder reports the model and
// token counts (ChatUpdate.Usage) and any steps of its own (ChatUpdate.StepStarted/StepEnded).
// Prices are the app's: nothing is hard-coded.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>What a <see cref="ChatRunStep"/> was.</summary>
public enum ChatRunStepKind
{
    /// <summary>A call to a model.</summary>
    Model,

    /// <summary>A tool call (recorded by the session for every <see cref="ToolCallPart"/>).</summary>
    Tool,

    /// <summary>A sub-agent's work.</summary>
    Agent,

    /// <summary>A wait for the person (recorded by the session for every <see cref="ApprovalPart"/>).</summary>
    Approval,

    /// <summary>Anything else the responder reports.</summary>
    Custom,

    /// <summary>
    /// A check on the input or output (a policy, a prompt-injection filter), reported with
    /// <see cref="ChatUpdate.GuardrailStarted"/> and <see cref="ChatUpdate.GuardrailEnded"/>. One that
    /// passed ends <see cref="ChatRunStepStatus.Done"/>; one that blocked ends
    /// <see cref="ChatRunStepStatus.Blocked"/>, never <see cref="ChatRunStepStatus.Error"/>, which stays for a check that crashed.
    /// </summary>
    Guardrail,
}

/// <summary>Where a <see cref="ChatRunStep"/> is.</summary>
public enum ChatRunStepStatus
{
    /// <summary>Started, not ended.</summary>
    Running,

    /// <summary>Ended normally.</summary>
    Done,

    /// <summary>Failed: the responder reported an error, or the reply failed while it ran.</summary>
    Error,

    /// <summary>
    /// Cut short, not failed: the person pressed Stop while it ran, or (for an approval) the reply ended
    /// before anyone answered. Its <see cref="ChatRunStep.EndedAt"/> is the moment the reply ended.
    /// </summary>
    Cancelled,

    /// <summary>An approval the person rejected (its <see cref="ChatRunStep.Output"/> is "Rejected"). An approved one is <see cref="Done"/>.</summary>
    Rejected,

    /// <summary>A tool that never ran: its approval was rejected, or the responder sent <see cref="ChatUpdate.ToolSkipped"/>.</summary>
    Skipped,

    /// <summary>
    /// A <see cref="ChatRunStepKind.Guardrail"/> that blocked: the check worked and said no (its
    /// <see cref="ChatRunStep.Output"/> says why). A guardrail that crashed is <see cref="Error"/>.
    /// </summary>
    Blocked,
}

/// <summary>How a <see cref="ChatRun"/> ended (<see cref="ChatRun.Outcome"/>).</summary>
public enum ChatRunOutcome
{
    /// <summary>The reply is still being written.</summary>
    Running,

    /// <summary>The responder finished.</summary>
    Done,

    /// <summary>The person pressed Stop (or the responder was cancelled): what arrived is kept.</summary>
    Stopped,

    /// <summary>The responder threw: <see cref="ChatRun.Error"/> says why.</summary>
    Error,
}

/// <summary>
/// One step of a <see cref="ChatRun"/>: a model call, a tool, an approval, a sub-agent. Steps nest
/// through <see cref="ParentId"/>. The values that change while the step runs are tracked: reading
/// them inside a reactive scope follows them.
/// </summary>
public sealed class ChatRunStep
{
    private readonly Signal<string?> _input;
    private readonly Signal<string?> _output = new(null);
    private readonly Signal<ChatRunStepStatus> _status = new(ChatRunStepStatus.Running);
    private readonly Signal<DateTimeOffset?> _endedAt = new(null);
    private readonly Signal<long?> _inputTokens = new(null);
    private readonly Signal<long?> _outputTokens = new(null);

    internal ChatRunStep(string id, string? parentId, ChatRunStepKind kind, string name, string? input, DateTimeOffset startedAt)
    {
        Id = id;
        ParentId = parentId;
        Kind = kind;
        Name = name;
        StartedAt = startedAt;
        _input = new Signal<string?>(input);
    }

    /// <summary>The step's id: the call id for a tool, the approval id for an approval, the responder's own otherwise.</summary>
    public string Id { get; }

    /// <summary>The step this one is part of, or null at the top level.</summary>
    public string? ParentId { get; }

    public ChatRunStepKind Kind { get; }

    /// <summary>The tool, model or agent name, or the approval's title.</summary>
    public string Name { get; }

    public DateTimeOffset StartedAt { get; }

    /// <summary>When it ended (tracked); null while it runs.</summary>
    public DateTimeOffset? EndedAt => _endedAt.Value;

    /// <summary>How long it took (tracked); null while it runs.</summary>
    public TimeSpan? Duration => EndedAt is { } end ? end - StartedAt : null;

    /// <summary>Running, done, failed, cancelled, rejected, skipped or blocked (tracked).</summary>
    public ChatRunStepStatus Status => _status.Value;

    /// <summary>What went in: a tool's arguments, a prompt (tracked).</summary>
    public string? Input => _input.Value;

    /// <summary>What came out: a tool's result, an answer, an error (tracked).</summary>
    public string? Output => _output.Value;

    /// <summary>Tokens the step read, if the responder said (tracked).</summary>
    public long? InputTokens => _inputTokens.Value;

    /// <summary>Tokens the step wrote, if the responder said (tracked).</summary>
    public long? OutputTokens => _outputTokens.Value;

    internal void AppendInput(string delta) => _input.Value = (_input.Peek() ?? "") + delta;

    internal void End(DateTimeOffset at, ChatRunStepStatus status, string? output, long? inputTokens = null, long? outputTokens = null)
    {
        if (_status.Peek() != ChatRunStepStatus.Running)
        {
            return;
        }

        _endedAt.Value = at;
        _status.Value = status;
        if (output is not null)
        {
            _output.Value = output;
        }

        if (inputTokens is not null)
        {
            _inputTokens.Value = inputTokens;
        }

        if (outputTokens is not null)
        {
            _outputTokens.Value = outputTokens;
        }
    }
}

/// <summary>
/// The record of one assistant reply (<see cref="ChatMessage.Run"/>): the model, the tokens, when it
/// started, when the first text arrived and when it ended, and its steps. The session fills it in;
/// <see cref="ChatSession.RunEnded"/> hands it over when the reply ends, to log or bill. The values
/// are tracked: reading them inside a reactive scope follows them while the reply streams.
/// </summary>
public sealed class ChatRun
{
    // Per app in the browser, per render on a server, so a server-rendered id matches the client's.
    private static readonly NetWasm.UI.RenderLocal<int[]> s_next = new(() => new int[1]);
    private readonly Signal<string?> _model = new(null);
    private readonly Signal<long?> _inputTokens = new(null);
    private readonly Signal<long?> _outputTokens = new(null);
    private readonly Signal<long?> _cachedInputTokens = new(null);
    private readonly Signal<DateTimeOffset?> _firstTextAt = new(null);
    private readonly Signal<DateTimeOffset?> _endedAt = new(null);
    private readonly Signal<string?> _error = new(null);
    private readonly Signal<ChatRunOutcome> _outcome = new(ChatRunOutcome.Running);
    private readonly Signal<IReadOnlyList<ChatRunStep>> _steps = new(Array.Empty<ChatRunStep>());

    internal ChatRun(DateTimeOffset startedAt)
    {
        Id = "run-" + (++s_next.Value[0]).ToString(CultureInfo.InvariantCulture);
        StartedAt = startedAt;
    }

    public string Id { get; }

    /// <summary>The model that answered, from the latest <see cref="ChatUpdate.Usage"/> that named one (tracked).</summary>
    public string? Model => _model.Value;

    /// <summary>Input tokens, summed over every <see cref="ChatUpdate.Usage"/> (tracked). Cached reads are counted apart, in <see cref="CachedInputTokens"/>.</summary>
    public long? InputTokens => _inputTokens.Value;

    /// <summary>Output tokens, summed over every <see cref="ChatUpdate.Usage"/> (tracked).</summary>
    public long? OutputTokens => _outputTokens.Value;

    /// <summary>Input tokens read from the model's cache, summed (tracked).</summary>
    public long? CachedInputTokens => _cachedInputTokens.Value;

    public DateTimeOffset StartedAt { get; }

    /// <summary>When the first answer text arrived (tracked).</summary>
    public DateTimeOffset? FirstTextAt => _firstTextAt.Value;

    /// <summary>When the reply ended, however it ended (tracked); null while it runs.</summary>
    public DateTimeOffset? EndedAt => _endedAt.Value;

    /// <summary>From start to end (tracked); null while it runs.</summary>
    public TimeSpan? Duration => EndedAt is { } end ? end - StartedAt : null;

    /// <summary>From start to the first answer text (tracked).</summary>
    public TimeSpan? TimeToFirstText => FirstTextAt is { } first ? first - StartedAt : null;

    /// <summary>Why the reply failed, or null (tracked).</summary>
    public string? Error => _error.Value;

    /// <summary>Running, done, stopped or failed (tracked). Set when the reply ends, with <see cref="EndedAt"/>.</summary>
    public ChatRunOutcome Outcome => _outcome.Value;

    /// <summary>The person stopped the reply: <see cref="Outcome"/> is <see cref="ChatRunOutcome.Stopped"/> (tracked).</summary>
    public bool Stopped => Outcome == ChatRunOutcome.Stopped;

    /// <summary>The steps, in the order they started (tracked).</summary>
    public IReadOnlyList<ChatRunStep> Steps => _steps.Value;

    /// <summary>The number of tool calls (tracked).</summary>
    public int ToolCount => Steps.Count(s => s.Kind == ChatRunStepKind.Tool);

    /// <summary>The step with this id, or null. Untracked.</summary>
    public ChatRunStep? FindStep(string id)
    {
        var steps = _steps.Peek();
        for (var i = steps.Count - 1; i >= 0; i--)
        {
            if (steps[i].Id == id)
            {
                return steps[i];
            }
        }

        return null;
    }

    internal void MarkFirstText(DateTimeOffset at)
    {
        if (_firstTextAt.Peek() is null)
        {
            _firstTextAt.Value = at;
        }
    }

    internal void AddUsage(ChatUsage usage)
    {
        if (usage.Model is { Length: > 0 } model)
        {
            _model.Value = model;
        }

        static long? Sum(long? a, long? b) => b is null ? a : (a ?? 0) + b;
        _inputTokens.Value = Sum(_inputTokens.Peek(), usage.InputTokens);
        _outputTokens.Value = Sum(_outputTokens.Peek(), usage.OutputTokens);
        _cachedInputTokens.Value = Sum(_cachedInputTokens.Peek(), usage.CachedInputTokens);
    }

    internal ChatRunStep StartStep(string id, string? parentId, ChatRunStepKind kind, string name, string? input, DateTimeOffset at)
    {
        var step = new ChatRunStep(id, parentId, kind, name, input, at);
        _steps.Value = _steps.Peek().Append(step).ToArray();
        return step;
    }

    // Ends the run: steps still running end with it, as done, cancelled (a Stop) or failed.
    internal void End(DateTimeOffset at, string? error, ChatRunOutcome outcome)
    {
        var status = outcome switch
        {
            ChatRunOutcome.Stopped => ChatRunStepStatus.Cancelled,
            ChatRunOutcome.Error => ChatRunStepStatus.Error,
            _ => ChatRunStepStatus.Done,
        };
        foreach (var step in _steps.Peek())
        {
            step.End(at, status, null);
        }

        _error.Value = error;
        _endedAt.Value = at;
        _outcome.Value = outcome;
    }
}

/// <summary>The price of a model, per million tokens, in the app's currency.</summary>
public sealed record ChatPrice(decimal InputPerMillion, decimal OutputPerMillion, decimal? CachedInputPerMillion = null);

/// <summary>
/// The app's price list: model name to <see cref="ChatPrice"/>. Nothing is built in, since prices
/// change; fill it from your own configuration. <see cref="Cost"/> prices a run; the run summary
/// under a reply shows it when <see cref="BzChat.Pricing"/> is set.
/// </summary>
public sealed class ChatPricing
{
    private readonly Dictionary<string, ChatPrice> _prices = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Written before the amount. Defaults to "$".</summary>
    public string CurrencySymbol { get; set; } = "$";

    /// <summary>Sets a model's price per million input, output and cached input tokens (cached defaults to the input price).</summary>
    public ChatPricing Add(string model, decimal inputPerMillion, decimal outputPerMillion, decimal? cachedInputPerMillion = null) =>
        Add(model, new ChatPrice(inputPerMillion, outputPerMillion, cachedInputPerMillion));

    public ChatPricing Add(string model, ChatPrice price)
    {
        _prices[model ?? throw new ArgumentNullException(nameof(model))] = price ?? throw new ArgumentNullException(nameof(price));
        return this;
    }

    /// <summary>The model's price, or null when it is not listed. Names compare without case.</summary>
    public ChatPrice? Find(string? model) => model is not null && _prices.TryGetValue(model, out var price) ? price : null;

    /// <summary>What the run cost: null when its model is unknown or unpriced, or it reported no tokens.</summary>
    public decimal? Cost(ChatRun run)
    {
        if (run is null || Find(run.Model) is not { } price)
        {
            return null;
        }

        var (input, output, cached) = (run.InputTokens, run.OutputTokens, run.CachedInputTokens);
        if (input is null && output is null && cached is null)
        {
            return null;
        }

        return ((input ?? 0) * price.InputPerMillion
            + (output ?? 0) * price.OutputPerMillion
            + (cached ?? 0) * (price.CachedInputPerMillion ?? price.InputPerMillion)) / 1_000_000m;
    }

    /// <summary>An amount as the summary shows it: "$0.0042", "$0.024", "$1.20".</summary>
    public string Format(decimal cost)
    {
        var format = Math.Abs(cost) < 1m ? "0.00##" : "0.00";
        return CurrencySymbol + cost.ToString(format, CultureInfo.InvariantCulture);
    }
}
