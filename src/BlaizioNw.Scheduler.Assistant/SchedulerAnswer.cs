using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// The unit tests compile this file on their own (no scheduler or UI types in it), under a namespace of their own, as
// SchedulerChromeText.cs.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>What a tool's answer is drawn as in the assistant panel: one card kind per kind of answer.</summary>
public enum SchedulerAnswerKind
{
    /// <summary>Only a sentence (a tool this panel draws no card for).</summary>
    Text,

    /// <summary><c>find_events</c>: rows of events.</summary>
    Events,

    /// <summary><c>find_free_time</c>: free slots.</summary>
    FreeTime,

    /// <summary><c>load_summary</c>: booked against capacity, per person.</summary>
    Load,

    /// <summary><c>list_conflicts</c>: problems, grouped by kind.</summary>
    Conflicts,

    /// <summary><c>critical_path</c>: the chain that decides the end, with slack.</summary>
    CriticalPath,

    /// <summary><c>what_changed</c>: changes, by event.</summary>
    Changes,

    /// <summary><c>explain_event</c>: facts about one event.</summary>
    Explain,

    /// <summary>A <c>propose_*</c> tool: a change to accept or reject.</summary>
    Proposal,

    /// <summary><c>select_events</c>, <c>go_to_date</c>, <c>accept_proposal</c>, <c>reject_proposal</c>: a status.</summary>
    Done,

    /// <summary>The tool said no (<c>{"error":…}</c>), or its answer could not be read.</summary>
    Error,
}

/// <summary>An event in an answer: <c>find_events</c>'s rows, a conflict's events, a step of the critical path.</summary>
public sealed record SchedulerAnswerEvent(int Id, string Name, string Resource, string Start, string End, string Status, int? Done = null, bool Conflict = false, bool Milestone = false);

/// <summary>A free slot (<c>find_free_time</c>).</summary>
public sealed record SchedulerAnswerSlot(string Start, string End, double Hours);

/// <summary>One person's load (<c>load_summary</c>): hours booked against hours available, and the days over.</summary>
public sealed record SchedulerAnswerLoad(string Resource, int ResourceId, double Booked, double Capacity, int Percent, IReadOnlyList<string> OverloadedDays)
{
    /// <summary>Booked beyond capacity in the range, or on any day of it.</summary>
    public bool Over => Percent > 100 || OverloadedDays.Count > 0;
}

/// <summary>A problem (<c>list_conflicts</c>): its key (for <c>propose_resolve</c>), kind, events and why.</summary>
public sealed record SchedulerAnswerConflict(string Key, string Kind, IReadOnlyList<int> Events, string? Resource, string Start, string End, string Reason);

/// <summary>A step of the critical path, with its slack in hours.</summary>
public sealed record SchedulerAnswerStep(int Id, string Name, string Start, string End, double Slack);

/// <summary>Where an event is (a change's before or after).</summary>
public sealed record SchedulerAnswerPlace(string Resource, string Start, string End);

/// <summary>A change (<c>what_changed</c>, or one of a proposal's): the event, what happened, before and after.</summary>
public sealed record SchedulerAnswerChange(int Id, string Name, IReadOnlyList<string> Kinds, string? Text, SchedulerAnswerPlace? Before, SchedulerAnswerPlace? After, bool KnockOn);

/// <summary>A fact about an event (<c>explain_event</c>), with the event or time it names.</summary>
public sealed record SchedulerAnswerFact(string Kind, string Text, int? Event, string? Time);

/// <summary>
/// A tool's JSON answer (<c>ScheduleTools.Invoke</c>, whoever called it: QuickAsk or a model), read into what its card shows.
/// It reads the JSON on its own (no serializer, no scheduler types), so the same mapping serves the panel and the unit tests.
/// </summary>
public sealed class SchedulerAnswer
{
    private SchedulerAnswer(string tool, string json)
    {
        Tool = tool;
        Json = json;
    }

    /// <summary>The tool's name.</summary>
    public string Tool { get; }

    /// <summary>The answer as the tool gave it.</summary>
    public string Json { get; }

    /// <summary>The card it is drawn as.</summary>
    public SchedulerAnswerKind Kind { get; private set; }

    /// <summary>The sentence the tool wrote (in the timeline's language), or the error's message.</summary>
    public string Summary { get; private set; } = "";

    /// <summary>Events found; with <see cref="Total"/> (more than listed when paged).</summary>
    public IReadOnlyList<SchedulerAnswerEvent> Events { get; private set; } = [];

    public int Total { get; private set; }

    public IReadOnlyList<SchedulerAnswerSlot> Slots { get; private set; } = [];

    /// <summary>The people a free-time answer is for.</summary>
    public IReadOnlyList<string> People { get; private set; } = [];

    public IReadOnlyList<SchedulerAnswerLoad> Load { get; private set; } = [];

    /// <summary>The range of a load answer (from, to).</summary>
    public string From { get; private set; } = "";

    public string To { get; private set; } = "";

    public IReadOnlyList<SchedulerAnswerConflict> Conflicts { get; private set; } = [];

    public IReadOnlyList<SchedulerAnswerStep> Chain { get; private set; } = [];

    /// <summary>The project's end (<c>critical_path</c>).</summary>
    public string ProjectEnd { get; private set; } = "";

    public IReadOnlyList<SchedulerAnswerChange> Changes { get; private set; } = [];

    /// <summary>The event explained (<c>explain_event</c>), or -1.</summary>
    public int EventId { get; private set; } = -1;

    public IReadOnlyList<SchedulerAnswerFact> Facts { get; private set; } = [];

    /// <summary>The proposal's id (a <c>propose_*</c> answer, or the one <c>accept_proposal</c> waits on).</summary>
    public string? ProposalId { get; private set; }

    /// <summary>A rule said no to the proposal (<see cref="Reason"/> says why).</summary>
    public bool Refused { get; private set; }

    public string? Reason { get; private set; }

    /// <summary>Changes past the ones listed.</summary>
    public int MoreChanges { get; private set; }

    /// <summary>The keys of the conflicts a proposal clears and makes.</summary>
    public IReadOnlyList<string> Clears { get; private set; } = [];

    public IReadOnlyList<string> Makes { get; private set; } = [];

    /// <summary>Where the plan ends before and after a proposal (both empty when it stays).</summary>
    public string EndBefore { get; private set; } = "";

    public string EndAfter { get; private set; } = "";

    /// <summary>A done answer's status: <c>selected</c>, <c>shown</c>, <c>accepted</c>, <c>rejected</c>, <c>waiting_for_person</c>.</summary>
    public string Status { get; private set; } = "";

    /// <summary>An error's code (<c>bad_input</c>, <c>unknown_tool</c>, <c>bad_json</c>, <c>not_found</c>, <c>failed</c>) and field.</summary>
    public string? ErrorCode { get; private set; }

    public string? ErrorField { get; private set; }

    /// <summary>The ids a card can select (events found, a conflict's, the chain, the changes).</summary>
    public IReadOnlyList<int> EventIds { get; private set; } = [];

    /// <summary>A proposal that waits for the person (<c>accept_proposal</c> answered <c>waiting_for_person</c>).</summary>
    public bool WaitingForPerson => Kind == SchedulerAnswerKind.Done && Status == "waiting_for_person";

    /// <summary>The card a tool's answer is drawn as, by the tool's name.</summary>
    public static SchedulerAnswerKind KindOf(string tool) => tool switch
    {
        "find_events" => SchedulerAnswerKind.Events,
        "find_free_time" => SchedulerAnswerKind.FreeTime,
        "load_summary" => SchedulerAnswerKind.Load,
        "list_conflicts" => SchedulerAnswerKind.Conflicts,
        "critical_path" => SchedulerAnswerKind.CriticalPath,
        "what_changed" => SchedulerAnswerKind.Changes,
        "explain_event" => SchedulerAnswerKind.Explain,
        "select_events" or "go_to_date" or "accept_proposal" or "reject_proposal" => SchedulerAnswerKind.Done,
        _ when tool.StartsWith("propose_", StringComparison.Ordinal) => SchedulerAnswerKind.Proposal,
        _ => SchedulerAnswerKind.Text,
    };

    /// <summary>Reads <paramref name="json"/>, the answer <paramref name="tool"/> gave.</summary>
    public static SchedulerAnswer FromTool(string tool, string? json)
    {
        var a = new SchedulerAnswer(tool, json ?? "");
        AnswerNode? root;
        try
        {
            root = AnswerJson.Parse(json ?? "");
        }
        catch (FormatException)
        {
            root = null;
        }

        if (root is null || root.Kind != 'o')
        {
            a.Kind = SchedulerAnswerKind.Error;
            a.ErrorCode = "bad_json";
            a.Summary = (json ?? "").Trim();
            return a;
        }

        if (root["error"] is { Kind: 'o' } error)
        {
            a.Kind = SchedulerAnswerKind.Error;
            a.ErrorCode = error["code"]?.Str;
            a.ErrorField = error["field"]?.Str;
            a.Summary = error["message"]?.Str ?? "";
            return a;
        }

        a.Kind = KindOf(tool);
        a.Summary = root["summary"]?.Str ?? "";
        var ids = new List<int>();
        switch (a.Kind)
        {
            case SchedulerAnswerKind.Events:
                a.Events = List(root["events"], EventOf);
                a.Total = root["total"]?.Int ?? a.Events.Count;
                foreach (var e in a.Events)
                {
                    ids.Add(e.Id);
                }

                break;
            case SchedulerAnswerKind.FreeTime:
                a.Slots = List(root["slots"], s => new SchedulerAnswerSlot(s["start"]?.Str ?? "", s["end"]?.Str ?? "", s["hours"]?.Num ?? 0));
                a.People = Strings(root["resources"]);
                break;
            case SchedulerAnswerKind.Load:
                a.From = root["from"]?.Str ?? "";
                a.To = root["to"]?.Str ?? "";
                a.Load = List(root["resources"], l => new SchedulerAnswerLoad(
                    l["resource"]?.Str ?? "", l["resource_id"]?.Int ?? -1, l["booked_hours"]?.Num ?? 0, l["capacity_hours"]?.Num ?? 0, l["percent"]?.Int ?? 0, Strings(l["overloaded_days"])));
                break;
            case SchedulerAnswerKind.Conflicts:
                a.Conflicts = List(root["conflicts"], ConflictOf);
                a.Total = root["total"]?.Int ?? a.Conflicts.Count;
                foreach (var c in a.Conflicts)
                {
                    ids.AddRange(c.Events);
                }

                break;
            case SchedulerAnswerKind.CriticalPath:
                a.Chain = List(root["chain"], StepOf);
                a.ProjectEnd = root["project_end"]?.Str ?? "";
                foreach (var s in a.Chain)
                {
                    ids.Add(s.Id);
                }

                break;
            case SchedulerAnswerKind.Changes:
                a.Changes = List(root["changes"], ChangeOf);
                foreach (var c in a.Changes)
                {
                    ids.Add(c.Id);
                }

                break;
            case SchedulerAnswerKind.Explain:
                a.EventId = root["id"]?.Int ?? -1;
                a.Facts = List(root["facts"], f => new SchedulerAnswerFact(f["kind"]?.Str ?? "", f["text"]?.Str ?? "", f["event"]?.Int, f["time"]?.Str));
                if (a.EventId >= 0)
                {
                    ids.Add(a.EventId);
                }

                break;
            case SchedulerAnswerKind.Proposal:
                a.ProposalId = root["proposal"]?.Str;
                a.Refused = root["refused"]?.Bool ?? false;
                a.Reason = root["reason"]?.Str;
                a.Changes = List(root["changes"], ChangeOf);
                a.MoreChanges = root["more_changes"]?.Int ?? 0;
                a.Clears = Strings(root["clears"]);
                a.Makes = Strings(root["makes"]);
                a.EndBefore = root["project_end_before"]?.Str ?? "";
                a.EndAfter = root["project_end_after"]?.Str ?? "";
                foreach (var c in a.Changes)
                {
                    ids.Add(c.Id);
                }

                break;
            case SchedulerAnswerKind.Done:
                a.Status = root["status"]?.Str ?? "";
                a.ProposalId = root["proposal"]?.Str;
                if (root["events"] is { Kind: 'a' } list)
                {
                    foreach (var x in list.Items)
                    {
                        if (x.Int is int id)
                        {
                            ids.Add(id);
                        }
                    }
                }

                break;
        }

        a.EventIds = Distinct(ids);
        return a;
    }

    /// <summary>
    /// An ISO 8601 time from an answer ("2026-12-14T10:00", "2026-12-14"), as written (the schedule's display zone), or null.
    /// </summary>
    public static DateTime? Time(string? iso) =>
        iso is { Length: > 0 } && DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    /// <summary>A number of hours as the cards write it: "2", "1.5", "0.25" (invariant, at most two decimals).</summary>
    public static string Hours(double hours) => Math.Round(hours, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static SchedulerAnswerEvent EventOf(AnswerNode e) => new(
        e["id"]?.Int ?? -1, e["name"]?.Str ?? "", e["resource"]?.Str ?? "", e["start"]?.Str ?? "", e["end"]?.Str ?? "", e["status"]?.Str ?? "",
        e["done"]?.Int, e["conflict"]?.Bool ?? false, e["milestone"]?.Bool ?? false);

    private static SchedulerAnswerConflict ConflictOf(AnswerNode c)
    {
        var events = new List<int>();
        if (c["events"] is { Kind: 'a' } list)
        {
            foreach (var x in list.Items)
            {
                if (x.Int is int id)
                {
                    events.Add(id);
                }
            }
        }

        return new SchedulerAnswerConflict(c["key"]?.Str ?? "", c["kind"]?.Str ?? "", events, c["resource"]?.Str, c["start"]?.Str ?? "", c["end"]?.Str ?? "", c["reason"]?.Str ?? "");
    }

    private static SchedulerAnswerStep StepOf(AnswerNode s) => new(s["id"]?.Int ?? -1, s["name"]?.Str ?? "", s["start"]?.Str ?? "", s["end"]?.Str ?? "", s["slack_hours"]?.Num ?? 0);

    private static SchedulerAnswerPlace? PlaceOf(AnswerNode? p) => p is { Kind: 'o' } ? new SchedulerAnswerPlace(p["resource"]?.Str ?? "", p["start"]?.Str ?? "", p["end"]?.Str ?? "") : null;

    private static SchedulerAnswerChange ChangeOf(AnswerNode c)
    {
        var kinds = Strings(c["kinds"]);
        if (kinds.Count == 0 && c["kind"]?.Str is { Length: > 0 } one)
        {
            kinds = [one];
        }

        return new SchedulerAnswerChange(c["id"]?.Int ?? -1, c["name"]?.Str ?? "", kinds, c["text"]?.Str, PlaceOf(c["before"]), PlaceOf(c["after"]), c["knock_on"]?.Bool ?? false);
    }

    private static IReadOnlyList<T> List<T>(AnswerNode? array, Func<AnswerNode, T> read)
    {
        if (array is not { Kind: 'a' })
        {
            return [];
        }

        var list = new List<T>(array.Items.Count);
        foreach (var item in array.Items)
        {
            if (item.Kind == 'o')
            {
                list.Add(read(item));
            }
        }

        return list;
    }

    private static IReadOnlyList<string> Strings(AnswerNode? array)
    {
        if (array is not { Kind: 'a' })
        {
            return [];
        }

        var list = new List<string>(array.Items.Count);
        foreach (var item in array.Items)
        {
            if (item.Str is { } s)
            {
                list.Add(s);
            }
        }

        return list;
    }

    private static IReadOnlyList<int> Distinct(List<int> ids)
    {
        var seen = new HashSet<int>();
        var list = new List<int>(ids.Count);
        foreach (var id in ids)
        {
            if (id >= 0 && seen.Add(id))
            {
                list.Add(id);
            }
        }

        return list;
    }
}

/// <summary>
/// The tool loop of the assistant panel, free of the scheduler and the UI: each call goes to <c>invoke</c> (the scheduler's
/// <c>ScheduleTools.Invoke</c>), its answer is read into a <see cref="SchedulerAnswer"/>, the proposals are kept by id, and an
/// <c>accept_proposal</c> that waits for the person (<c>RequireHumanAccept</c>) names the proposal to show for approval.
/// </summary>
public sealed class SchedulerToolFlow(Func<string, string?, string> invoke, Func<string, string?, CancellationToken, Task<string>>? invokeAsync = null)
{
    private readonly Dictionary<string, SchedulerAnswer> _proposals = new(StringComparer.Ordinal);

    /// <summary>The proposals made so far, by id (the latest answer for each).</summary>
    public IReadOnlyDictionary<string, SchedulerAnswer> Proposals => _proposals;

    /// <summary>The last call, or null.</summary>
    public SchedulerToolStep? Last { get; private set; }

    /// <summary>Runs one tool call.</summary>
    public SchedulerToolStep Call(string name, string? arguments)
    {
        var args = string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments!;
        return Read(name, args, invoke(name, args));
    }

    /// <summary>
    /// Runs one tool call without holding up the page: with <c>invokeAsync</c> (the scheduler's <c>ScheduleTools.InvokeAsync</c>)
    /// a large proposal is worked out a slice a frame; without it, the same as <see cref="Call"/>.
    /// </summary>
    public async Task<SchedulerToolStep> CallAsync(string name, string? arguments, CancellationToken cancellationToken = default)
    {
        var args = string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments!;
        var result = invokeAsync is null ? invoke(name, args) : await invokeAsync(name, args, cancellationToken);
        return Read(name, args, result);
    }

    private SchedulerToolStep Read(string name, string args, string result)
    {
        var answer = SchedulerAnswer.FromTool(name, result);
        if (answer.Kind == SchedulerAnswerKind.Proposal && answer.ProposalId is { Length: > 0 } id)
        {
            _proposals[id] = answer;
        }

        SchedulerAnswer? approval = null;
        if (answer.WaitingForPerson)
        {
            var wanted = answer.ProposalId ?? AnswerJson.Parse(args)?["proposal"]?.Str;
            if (wanted is not null && _proposals.TryGetValue(wanted, out var p))
            {
                approval = p;
            }
        }

        return Last = new SchedulerToolStep(name, args, result, answer, approval);
    }
}

/// <summary>One tool call of the loop: its name, arguments, JSON answer, the answer read, and the proposal it asks the person about.</summary>
public sealed record SchedulerToolStep(string Name, string Arguments, string Result, SchedulerAnswer Answer, SchedulerAnswer? Approval)
{
    public bool IsError => Answer.Kind == SchedulerAnswerKind.Error;
}

/// <summary>A small JSON reader for the tools' answers (objects, arrays, strings, numbers, true, false, null).</summary>
internal sealed class AnswerNode
{
    private Dictionary<string, AnswerNode>? _fields;

    /// <summary>'o' object, 'a' array, 's' string, 'n' number, 'b' boolean, 'z' null.</summary>
    public char Kind { get; init; }

    public string? Str { get; init; }

    public double? Num { get; init; }

    public bool? Bool { get; init; }

    public List<AnswerNode> Items { get; } = [];

    public int? Int => Num is double d && Math.Abs(d - Math.Round(d)) < 1e-9 && Math.Abs(d) < int.MaxValue ? (int)Math.Round(d) : null;

    public AnswerNode? this[string key] => _fields is not null && _fields.TryGetValue(key, out var v) && v.Kind != 'z' ? v : null;

    internal void Set(string key, AnswerNode value) => (_fields ??= new Dictionary<string, AnswerNode>(StringComparer.Ordinal))[key] = value;
}

internal static class AnswerJson
{
    public static AnswerNode? Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var i = 0;
        var value = Value(text, ref i);
        Skip(text, ref i);
        return i == text.Length ? value : throw new FormatException("Text after the JSON value.");
    }

    private static void Skip(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }
    }

    private static AnswerNode Value(string s, ref int i)
    {
        Skip(s, ref i);
        if (i >= s.Length)
        {
            throw new FormatException("The JSON ends early.");
        }

        switch (s[i])
        {
            case '{':
            {
                var o = new AnswerNode { Kind = 'o' };
                i++;
                Skip(s, ref i);
                if (i < s.Length && s[i] == '}')
                {
                    i++;
                    return o;
                }

                while (true)
                {
                    Skip(s, ref i);
                    var key = String(s, ref i);
                    Skip(s, ref i);
                    Expect(s, ref i, ':');
                    o.Set(key, Value(s, ref i));
                    Skip(s, ref i);
                    if (i < s.Length && s[i] == ',')
                    {
                        i++;
                        continue;
                    }

                    Expect(s, ref i, '}');
                    return o;
                }
            }

            case '[':
            {
                var a = new AnswerNode { Kind = 'a' };
                i++;
                Skip(s, ref i);
                if (i < s.Length && s[i] == ']')
                {
                    i++;
                    return a;
                }

                while (true)
                {
                    a.Items.Add(Value(s, ref i));
                    Skip(s, ref i);
                    if (i < s.Length && s[i] == ',')
                    {
                        i++;
                        continue;
                    }

                    Expect(s, ref i, ']');
                    return a;
                }
            }

            case '"':
                return new AnswerNode { Kind = 's', Str = String(s, ref i) };
            case 't' when Word(s, ref i, "true"):
                return new AnswerNode { Kind = 'b', Bool = true };
            case 'f' when Word(s, ref i, "false"):
                return new AnswerNode { Kind = 'b', Bool = false };
            case 'n' when Word(s, ref i, "null"):
                return new AnswerNode { Kind = 'z' };
            default:
            {
                var start = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] is '-' or '+' or '.' or 'e' or 'E'))
                {
                    i++;
                }

                if (i == start || !double.TryParse(s.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                {
                    throw new FormatException("Not a JSON value at " + start.ToString(CultureInfo.InvariantCulture) + ".");
                }

                return new AnswerNode { Kind = 'n', Num = d };
            }
        }
    }

    private static bool Word(string s, ref int i, string word)
    {
        if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0)
        {
            return false;
        }

        i += word.Length;
        return true;
    }

    private static void Expect(string s, ref int i, char c)
    {
        if (i >= s.Length || s[i] != c)
        {
            throw new FormatException("Expected '" + c + "' at " + i.ToString(CultureInfo.InvariantCulture) + ".");
        }

        i++;
    }

    private static string String(string s, ref int i)
    {
        Expect(s, ref i, '"');
        var b = new StringBuilder();
        while (i < s.Length && s[i] != '"')
        {
            var c = s[i++];
            if (c != '\\')
            {
                b.Append(c);
                continue;
            }

            if (i >= s.Length)
            {
                break;
            }

            var e = s[i++];
            switch (e)
            {
                case 'n': b.Append('\n'); break;
                case 't': b.Append('\t'); break;
                case 'r': b.Append('\r'); break;
                case 'b': b.Append('\b'); break;
                case 'f': b.Append('\f'); break;
                case 'u' when i + 4 <= s.Length:
                    b.Append((char)int.Parse(s.AsSpan(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                    break;
                default: b.Append(e); break;
            }
        }

        Expect(s, ref i, '"');
        return b.ToString();
    }
}
