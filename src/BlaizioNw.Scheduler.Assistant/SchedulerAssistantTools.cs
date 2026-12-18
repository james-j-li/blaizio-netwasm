using BlaizioNw.Ui;
using NetWasm.UI.Reactive;
using Scheduling.Assistant;
using Scheduling.Calendar;
using Scheduling.Timeline;

namespace BlaizioNw.Scheduler;

/// <summary>
/// The scheduler's 19 tools (<see cref="ScheduleTools"/>) as a host hands them to its own model, with
/// <c>RequireHumanAccept</c> on: the model may ask and propose, and a proposal is previewed as ghosts on the chart (or on the
/// calendar on screen); a change happens only when the person presses Accept on its card. <see cref="DescribeJson"/> is the
/// tool list to give the model, <see cref="Invoke"/> runs one call and answers its JSON, and <see cref="Call"/> runs one
/// call as the updates of a chat reply (the tool call, then its card), for a <see cref="ChatResponder"/>.
/// </summary>
/// <example><code>
/// // in your ChatResponder, for each tool call your model makes:
/// await foreach (var update in tools.Call(call.Name, call.ArgumentsJson, call.Id, ct))
///     yield return update;
/// var answer = tools.LastResult;   // the JSON to send back to the model
/// </code></example>
public sealed class SchedulerAssistantTools
{
    private readonly TimelineModel _timeline;
    private readonly Func<CalendarModel?>? _calendar;
    private readonly ScheduleTools _tools;
    private readonly SchedulerToolFlow _flow;
    private readonly Dictionary<string, Proposal> _proposals = new(StringComparer.Ordinal);
    private int _calls;

    /// <summary>The tools over <paramref name="timeline"/>; <paramref name="calendar"/> names the calendar on screen (null while the timeline shows).</summary>
    public SchedulerAssistantTools(TimelineModel timeline, AssistantOptions? options = null, Func<CalendarModel?>? calendar = null)
        : this(new ScheduleAssistant(timeline, options), timeline, calendar)
    {
    }

    /// <summary>The tools of an assistant you made yourself.</summary>
    public SchedulerAssistantTools(ScheduleAssistant assistant, TimelineModel timeline, Func<CalendarModel?>? calendar = null)
    {
        Assistant = assistant;
        _timeline = timeline;
        _calendar = calendar;
        _tools = new ScheduleTools(assistant, new ScheduleToolsOptions
        {
            RequireHumanAccept = true,
            OnSelect = ids =>
            {
                if (_calendar?.Invoke() is { } cal && ids.Count > 0 && _timeline.Schedule.Events[ids[0]] is { } e)
                {
                    cal.GoTo(_timeline.Schedule.ToDisplay(e.Start).Date);
                }
            },
            OnGoToDate = t =>
            {
                if (_calendar?.Invoke() is { } cal)
                {
                    cal.GoTo(_timeline.Schedule.ToDisplay(t).Date);
                }
            },
        });
        _flow = new SchedulerToolFlow(_tools.Invoke, _tools.InvokeAsync);
    }

    /// <summary>The assistant the tools ask (its questions, proposals and words).</summary>
    public ScheduleAssistant Assistant { get; }

    /// <summary>The scheduler's tools themselves.</summary>
    public ScheduleTools Tools => _tools;

    /// <summary>The tools as definitions (name, description, JSON Schema, a sample input).</summary>
    public IReadOnlyList<ToolDefinition> Describe() => _tools.Describe();

    /// <summary>The tool list as JSON (<c>[{name, description, input_schema}]</c>), for the model's request.</summary>
    public string DescribeJson() => _tools.DescribeJson();

    /// <summary>The JSON answer of the last call (send it back to the model), or "".</summary>
    public string LastResult => _flow.Last?.Result ?? "";

    /// <summary>The last call, read (its card).</summary>
    public SchedulerToolStep? LastStep => _flow.Last;

    /// <summary>
    /// Raised when a proposal is to be shown to the person: made by a <c>propose_*</c> call, or asked again by an
    /// <c>accept_proposal</c> that waits for the person. The assistant panel shows its card (Accept, Reject) and the ghosts.
    /// </summary>
    public event Action<SchedulerProposalCard>? ProposalShown;

    /// <summary>
    /// Runs one tool call and answers its JSON (never throws). A proposal is previewed and kept for its card; nothing in the
    /// schedule changes (<c>accept_proposal</c> answers <c>waiting_for_person</c>).
    /// </summary>
    public string Invoke(string name, string? jsonArguments) => Run(name, jsonArguments).Step.Result;

    /// <summary>
    /// Runs one tool call as the updates of a chat reply: the call (<see cref="BzToolCall"/>, with its arguments and JSON
    /// answer), then the answer's card. A proposal first says it is being worked out and is then worked out a slice a frame
    /// (<c>ScheduleTools.InvokeAsync</c>), so a large one (levelling hundreds of events) never freezes the page.
    /// </summary>
    public async IAsyncEnumerable<ChatUpdate> Call(string name, string? jsonArguments, string? callId = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var id = callId ?? "call-" + (++_calls).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var args = string.IsNullOrWhiteSpace(jsonArguments) ? "{}" : jsonArguments!;
        yield return ChatUpdate.ToolStarted(id, name, args);
        if (SchedulerAnswer.KindOf(name) == SchedulerAnswerKind.Proposal)
        {
            yield return new ChatUpdate(Status: _timeline.T(ChromeText.AskWorking));
            // Two frames: the status paints before the work starts.
            await Task.Delay(32, cancellationToken);
        }

        // The async form works a large proposal out a slice a frame (levelling hundreds of events no longer blocks the page).
        var (step, card) = Show(await _flow.CallAsync(name, args, cancellationToken));
        yield return ChatUpdate.ToolEnded(id, step.Result, step.IsError);
        yield return new ChatUpdate(Status: "");
        if (card is not null)
        {
            yield return ChatUpdate.View(SchedulerAnswerCard.ViewKind, card, name);
        }
    }

    /// <summary>One call: its step and the card to show (null for a tool with nothing to show).</summary>
    internal (SchedulerToolStep Step, SchedulerAnswerCard? Card) Run(string name, string? jsonArguments) =>
        Show(_flow.Call(name, jsonArguments));

    /// <summary>A call made: keeps its proposal and makes its card.</summary>
    private (SchedulerToolStep Step, SchedulerAnswerCard? Card) Show(SchedulerToolStep step)
    {
        var answer = step.Answer;
        if (answer.Kind == SchedulerAnswerKind.Proposal && _tools.LastResult is Proposal proposal && answer.ProposalId is { } pid)
        {
            _proposals[pid] = proposal;
            var card = new SchedulerProposalCard(answer, proposal, this);
            if (!proposal.Refused)
            {
                card.Open();
            }

            ProposalShown?.Invoke(card);
            return (step, card);
        }

        if (step.Approval is { ProposalId: { } waiting } && _proposals.TryGetValue(waiting, out var again))
        {
            // The model asked to apply it: the person answers on its card (shown again if it was closed meanwhile).
            var card = new SchedulerProposalCard(step.Approval, again, this);
            card.Open();
            ProposalShown?.Invoke(card);
            return (step, card);
        }

        return (step, answer.Kind is SchedulerAnswerKind.Text ? null : new SchedulerAnswerCard(answer));
    }

    /// <summary>Previews a proposal where the person looks: the calendar on screen, else the timeline.</summary>
    internal ProposalPreview Preview(Proposal proposal) =>
        _calendar?.Invoke() is { } cal ? cal.Preview(proposal) : _timeline.Preview(proposal);

    internal TimelineModel Timeline => _timeline;

    // An answered proposal is kept no longer (a later accept_proposal for it is answered by the tools as not open).
    internal void Forget(Proposal proposal)
    {
        foreach (var (id, p) in _proposals)
        {
            if (ReferenceEquals(p, proposal))
            {
                _proposals.Remove(id);
                return;
            }
        }
    }

    internal CalendarModel? Calendar => _calendar?.Invoke();
}

/// <summary>A tool's answer as a card in the assistant panel (the spec of a chat view of kind <see cref="ViewKind"/>).</summary>
public class SchedulerAnswerCard(SchedulerAnswer answer)
{
    /// <summary>The chat view kind the panel draws these as.</summary>
    public const string ViewKind = "bz-scheduler-answer";

    public SchedulerAnswer Answer { get; } = answer;

    /// <summary>The event in context when the question was asked (the selected one): free slots offer "Use this slot" for it.</summary>
    public int? Target { get; init; }

    /// <summary>The ready questions to offer (an answer to text that could not be read).</summary>
    public IReadOnlyList<string> Suggestions { get; init; } = [];
}

/// <summary>
/// A proposal's card: the change, previewed as ghosts while it waits, and the person's Accept or Reject (a
/// <see cref="BzApproval"/>). Another edit or another preview closes it ("No longer open").
/// </summary>
public sealed class SchedulerProposalCard : SchedulerAnswerCard
{
    private readonly SchedulerAssistantTools _tools;
    private bool _answering;

    internal SchedulerProposalCard(SchedulerAnswer answer, Proposal proposal, SchedulerAssistantTools tools)
        : base(answer)
    {
        Proposal = proposal;
        _tools = tools;
        Approval = new ApprovalPart("proposal-" + proposal.Id + "-" + Guid.NewGuid().ToString("N")[..6], proposal.Summary);
        if (proposal.Refused)
        {
            Approval.State.Value = ApprovalState.Cancelled;
        }
    }

    /// <summary>The proposal.</summary>
    public Proposal Proposal { get; }

    /// <summary>The ghosts on screen while it waits.</summary>
    public ProposalPreview? Preview { get; private set; }

    /// <summary>Waiting, then Approved (accepted), Rejected or Cancelled (closed by another edit, or refused).</summary>
    public ApprovalPart Approval { get; }

    /// <summary>Called after Accept applied it (true) or Reject dropped it (false).</summary>
    public Action<SchedulerProposalCard, bool>? Answered { get; set; }

    internal void Open()
    {
        Preview = _tools.Preview(Proposal);
        var preview = Preview;
        // Another edit, another preview or a reject elsewhere closes it: the card says so.
        // Once answered it reads nothing more, so its next run lets go of the (static) signal and the card can be collected.
        _ = new Effect(() =>
        {
            if (Approval.State.Peek() != ApprovalState.Waiting)
            {
                _tools.Forget(Proposal);
                return;
            }

            _ = ProposalPreview.Changed.Value;
            if (!_answering && (!preview.IsOpen || !ReferenceEquals(ProposalPreview.Current, preview)))
            {
                Approval.State.Value = ApprovalState.Cancelled;
            }
        });
    }

    /// <summary>Applies the proposal (one undo step) or drops it; the ghosts go either way.</summary>
    public void Decide(bool accept)
    {
        if (Approval.State.Peek() != ApprovalState.Waiting || Preview is not { } preview)
        {
            return;
        }

        _answering = true;
        try
        {
            AnswerCore(preview, accept);
        }
        finally
        {
            _answering = false;
            _tools.Forget(Proposal);
        }
    }

    private void AnswerCore(ProposalPreview preview, bool accept)
    {
        if (accept)
        {
            var done = preview.Accept();
            Approval.State.Value = done ? ApprovalState.Approved : ApprovalState.Cancelled;
            if (done)
            {
                Answered?.Invoke(this, true);
            }
        }
        else
        {
            preview.Reject();
            Approval.State.Value = ApprovalState.Rejected;
            Answered?.Invoke(this, false);
        }
    }
}
