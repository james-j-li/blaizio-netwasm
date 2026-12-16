using BlaizioNw.Tests.SchedulerChrome;

namespace BlaizioNw.Tests;

/// <summary>
/// The assistant panel's answer cards (BlaizioNw.Scheduler.Assistant, SchedulerAnswer.cs, compiled in on its own): each
/// tool's JSON answer read into the card it is drawn as, for every kind of tool result; errors and bad JSON; and the tool
/// loop (SchedulerToolFlow) round trip with RequireHumanAccept: a proposal, then accept_proposal answering
/// waiting_for_person names that proposal for the approval card. The JSON is the shape Scheduling.Assistant's ScheduleTools
/// writes (tests/e2e/scheduler-assistant.mjs runs the real tools in a browser).
/// </summary>
public class SchedulerAnswerTests
{
    private const string Events = """
        {"summary":"Ana has 2 events this week.","total":3,"offset":0,"next_offset":2,
         "events":[{"id":4,"name":"Design review","resource":"Ana","start":"2026-12-07T09:00","end":"2026-12-07T12:00","status":"in_progress","done":40,"conflict":true},
                   {"id":9,"name":"Launch","resource":"Ana","start":"2026-12-11T00:00","end":"2026-12-11T00:00","status":"not_started","milestone":true}]}
        """;

    private const string Proposal = """
        {"proposal":"p1","summary":"Move Design review to Thursday 10:00.","changes":[
           {"id":4,"name":"Design review","kinds":["move"],"before":{"resource":"Ana","start":"2026-12-07T09:00","end":"2026-12-07T12:00"},"after":{"resource":"Ana","start":"2026-12-10T10:00","end":"2026-12-10T13:00"}},
           {"id":5,"name":"Prototype","kinds":["move"],"knock_on":true,"before":{"resource":"Ben","start":"2026-12-08T09:00","end":"2026-12-09T17:00"},"after":{"resource":"Ben","start":"2026-12-11T09:00","end":"2026-12-14T17:00"}}],
         "more_changes":1,"clears":["overlap:4:7"],"makes":[],"project_end_before":"2026-12-18","project_end_after":"2026-12-21","next":"accept_proposal"}
        """;

    public static TheoryData<string, string, SchedulerAnswerKind> EveryKind() => new()
    {
        { "find_events", Events, SchedulerAnswerKind.Events },
        { "find_free_time", """{"summary":"2 free slots.","resources":["Ana","Ben"],"slots":[{"start":"2026-12-09T13:00","end":"2026-12-09T15:00","hours":2},{"start":"2026-12-10T09:00","end":"2026-12-10T11:30","hours":2.5}]}""", SchedulerAnswerKind.FreeTime },
        { "load_summary", """{"summary":"Ben is over.","from":"2026-12-01","to":"2026-12-31","booked_hours":120,"capacity_hours":160,"percent":75,"resources":[{"resource":"Ana","resource_id":1,"booked_hours":30,"capacity_hours":40,"percent":75,"overloaded_days":[]},{"resource":"Ben","resource_id":2,"booked_hours":52,"capacity_hours":40,"percent":130,"overloaded_days":["2026-12-08"]}]}""", SchedulerAnswerKind.Load },
        { "list_conflicts", """{"summary":"2 problems.","total":2,"offset":0,"conflicts":[{"key":"overlap:4:7","kind":"overlap","events":[4,7],"resource":"Ana","start":"2026-12-07T10:00","end":"2026-12-07T11:00","reason":"Design review and Client call overlap."},{"key":"deadline:8","kind":"deadline","events":[8],"start":"2026-12-09T00:00","end":"2026-12-09T00:00","reason":"Testing ends after its deadline."}]}""", SchedulerAnswerKind.Conflicts },
        { "critical_path", """{"summary":"3 events set the end.","project_end":"2026-12-18T17:00","chain":[{"id":1,"name":"Spec","start":"2026-12-01T09:00","end":"2026-12-03T17:00","slack_hours":0},{"id":2,"name":"Build","start":"2026-12-04T09:00","end":"2026-12-15T17:00","slack_hours":0},{"id":3,"name":"Ship","start":"2026-12-18T09:00","end":"2026-12-18T17:00","slack_hours":0.5}]}""", SchedulerAnswerKind.CriticalPath },
        { "what_changed", """{"summary":"1 change.","revision":7,"changes":[{"id":4,"name":"Design review","kinds":["move"],"kind":"move","text":"Moved to Thursday.","before":{"resource":"Ana","start":"2026-12-07T09:00","end":"2026-12-07T12:00"},"after":{"resource":"Ana","start":"2026-12-10T10:00","end":"2026-12-10T13:00"}}]}""", SchedulerAnswerKind.Changes },
        { "explain_event", """{"summary":"Testing is late.","id":8,"status":"late","slack_hours":-16,"facts":[{"kind":"deadline","text":"Its deadline is Wednesday.","time":"2026-12-09T00:00"},{"kind":"depends","text":"It waits for Build.","event":2}]}""", SchedulerAnswerKind.Explain },
        { "propose_move", Proposal, SchedulerAnswerKind.Proposal },
        { "propose_resolve", Proposal, SchedulerAnswerKind.Proposal },
        { "select_events", """{"summary":"Selected 2 events.","status":"selected","events":[4,7]}""", SchedulerAnswerKind.Done },
        { "go_to_date", """{"summary":"Showing 14 December.","status":"shown","date":"2026-12-14"}""", SchedulerAnswerKind.Done },
        { "accept_proposal", """{"summary":"Waiting for the person to accept.","status":"waiting_for_person","proposal":"p1"}""", SchedulerAnswerKind.Done },
        { "reject_proposal", """{"summary":"Dropped.","status":"rejected","proposal":"p1"}""", SchedulerAnswerKind.Done },
        { "some_new_tool", """{"summary":"Something else."}""", SchedulerAnswerKind.Text },
        { "find_events", """{"error":{"code":"bad_argument","message":"from: not a date","field":"from"}}""", SchedulerAnswerKind.Error },
        { "find_events", "not json", SchedulerAnswerKind.Error },
    };

    [Theory]
    [MemberData(nameof(EveryKind))]
    public void Every_tool_result_maps_to_its_card(string tool, string json, SchedulerAnswerKind kind)
    {
        var a = SchedulerAnswer.FromTool(tool, json);
        Assert.Equal(kind, a.Kind);
        Assert.Equal(tool, a.Tool);
        Assert.False(string.IsNullOrWhiteSpace(a.Summary));
    }

    [Fact]
    public void Every_card_kind_is_covered()
    {
        var covered = EveryKind().Select(row => (SchedulerAnswerKind)row[2]).ToHashSet();
        foreach (var kind in Enum.GetValues<SchedulerAnswerKind>())
        {
            Assert.Contains(kind, covered);
        }
    }

    [Fact]
    public void Events_read_their_rows_total_and_flags()
    {
        var a = SchedulerAnswer.FromTool("find_events", Events);
        Assert.Equal(3, a.Total);
        Assert.Equal(2, a.Events.Count);
        Assert.Equal(new SchedulerAnswerEvent(4, "Design review", "Ana", "2026-12-07T09:00", "2026-12-07T12:00", "in_progress", 40, Conflict: true), a.Events[0]);
        Assert.True(a.Events[1].Milestone);
        Assert.Null(a.Events[1].Done);
        Assert.Equal([4, 9], a.EventIds);
    }

    [Fact]
    public void Free_time_load_conflicts_chain_changes_and_facts_read_their_parts()
    {
        var free = SchedulerAnswer.FromTool("find_free_time", (string)EveryKind().First(r => (string)r[0] == "find_free_time")[1]);
        Assert.Equal(["Ana", "Ben"], free.People);
        Assert.Equal(2.5, free.Slots[1].Hours);
        Assert.Equal("2.5", SchedulerAnswer.Hours(free.Slots[1].Hours));

        var load = SchedulerAnswer.FromTool("load_summary", (string)EveryKind().First(r => (string)r[0] == "load_summary")[1]);
        Assert.Equal("2026-12-01", load.From);
        Assert.False(load.Load[0].Over);
        Assert.True(load.Load[1].Over);
        Assert.Equal(130, load.Load[1].Percent);
        Assert.Equal(["2026-12-08"], load.Load[1].OverloadedDays);

        var conflicts = SchedulerAnswer.FromTool("list_conflicts", (string)EveryKind().First(r => (string)r[0] == "list_conflicts")[1]);
        Assert.Equal(2, conflicts.Conflicts.Count);
        Assert.Equal("overlap", conflicts.Conflicts[0].Kind);
        Assert.Equal([4, 7], conflicts.Conflicts[0].Events);
        Assert.Null(conflicts.Conflicts[1].Resource);
        Assert.Equal([4, 7, 8], conflicts.EventIds);

        var chain = SchedulerAnswer.FromTool("critical_path", (string)EveryKind().First(r => (string)r[0] == "critical_path")[1]);
        Assert.Equal(3, chain.Chain.Count);
        Assert.Equal(0.5, chain.Chain[2].Slack);
        Assert.Equal("2026-12-18T17:00", chain.ProjectEnd);

        var changes = SchedulerAnswer.FromTool("what_changed", (string)EveryKind().First(r => (string)r[0] == "what_changed")[1]);
        Assert.Equal("Moved to Thursday.", changes.Changes[0].Text);
        Assert.Equal("2026-12-10T10:00", changes.Changes[0].After!.Start);

        var explain = SchedulerAnswer.FromTool("explain_event", (string)EveryKind().First(r => (string)r[0] == "explain_event")[1]);
        Assert.Equal(8, explain.EventId);
        Assert.Equal(2, explain.Facts.Count);
        Assert.Equal(2, explain.Facts[1].Event);
        Assert.Equal("2026-12-09T00:00", explain.Facts[0].Time);
    }

    [Fact]
    public void A_proposal_reads_its_changes_before_and_after_and_what_it_clears()
    {
        var a = SchedulerAnswer.FromTool("propose_move", Proposal);
        Assert.Equal("p1", a.ProposalId);
        Assert.False(a.Refused);
        Assert.Equal(2, a.Changes.Count);
        Assert.False(a.Changes[0].KnockOn);
        Assert.True(a.Changes[1].KnockOn);
        Assert.Equal("2026-12-07T09:00", a.Changes[0].Before!.Start);
        Assert.Equal("2026-12-10T10:00", a.Changes[0].After!.Start);
        Assert.Equal(1, a.MoreChanges);
        Assert.Equal(["overlap:4:7"], a.Clears);
        Assert.Empty(a.Makes);
        Assert.Equal("2026-12-21", a.EndAfter);
    }

    [Fact]
    public void A_refused_proposal_says_why()
    {
        var a = SchedulerAnswer.FromTool("propose_move", """{"proposal":"","summary":"Cannot move a locked event.","refused":true,"reason":"locked","changes":[]}""");
        Assert.Equal(SchedulerAnswerKind.Proposal, a.Kind);
        Assert.True(a.Refused);
        Assert.Equal("locked", a.Reason);
    }

    [Fact]
    public void An_error_keeps_its_code_field_and_message()
    {
        var a = SchedulerAnswer.FromTool("find_events", """{"error":{"code":"bad_argument","message":"from: not a date","field":"from"}}""");
        Assert.Equal("bad_argument", a.ErrorCode);
        Assert.Equal("from", a.ErrorField);
        Assert.Equal("from: not a date", a.Summary);
        Assert.Equal("bad_json", SchedulerAnswer.FromTool("find_events", "{\"summary\":").ErrorCode);
    }

    [Fact]
    public void Strings_keep_their_escapes()
    {
        var a = SchedulerAnswer.FromTool("find_events", """{"summary":"Line \"one\"\nand é 😀","total":0,"offset":0,"events":[]}""");
        Assert.Equal("Line \"one\"\nand é 😀", a.Summary);
    }

    [Fact]
    public void Times_read_as_written()
    {
        Assert.Equal(new DateTime(2026, 12, 14, 10, 0, 0), SchedulerAnswer.Time("2026-12-14T10:00"));
        Assert.Equal(new DateTime(2026, 12, 14), SchedulerAnswer.Time("2026-12-14"));
        Assert.Null(SchedulerAnswer.Time(""));
        Assert.Null(SchedulerAnswer.Time("soon"));
    }

    [Fact]
    public void The_tool_loop_round_trip_with_RequireHumanAccept_names_the_proposal_to_approve()
    {
        // A stand-in for ScheduleTools.Invoke with RequireHumanAccept on: a proposal, then accept_proposal waits for the person.
        var calls = new List<(string Name, string Args)>();
        var flow = new SchedulerToolFlow((name, args) =>
        {
            calls.Add((name, args!));
            return name switch
            {
                "propose_move" => Proposal,
                "accept_proposal" => """{"summary":"Waiting for the person to accept.","status":"waiting_for_person","proposal":"p1"}""",
                "reject_proposal" => """{"summary":"Dropped.","status":"rejected","proposal":"p1"}""",
                _ => """{"error":{"code":"unknown_tool","message":"No such tool."}}""",
            };
        });

        var proposed = flow.Call("propose_move", """{"event":4,"start":"2026-12-10T10:00"}""");
        Assert.Equal(SchedulerAnswerKind.Proposal, proposed.Answer.Kind);
        Assert.Null(proposed.Approval);
        Assert.True(flow.Proposals.ContainsKey("p1"));

        var accept = flow.Call("accept_proposal", """{"proposal":"p1"}""");
        Assert.True(accept.Answer.WaitingForPerson);
        Assert.Same(flow.Proposals["p1"], accept.Approval);
        Assert.Same(accept, flow.Last);
        Assert.Equal("""{"proposal":"p1"}""", accept.Arguments);

        // Without arguments: "{}" goes to the tools.
        var unknown = flow.Call("nope", null);
        Assert.True(unknown.IsError);
        Assert.Equal("{}", calls[^1].Args);

        // A rejection is no approval.
        Assert.Null(flow.Call("reject_proposal", """{"proposal":"p1"}""").Approval);
    }

    [Fact]
    public void Accept_names_the_proposal_from_its_arguments_when_the_answer_does_not()
    {
        var flow = new SchedulerToolFlow((name, _) => name == "accept_proposal"
            ? """{"summary":"Waiting.","status":"waiting_for_person"}"""
            : Proposal);
        flow.Call("propose_resolve", """{"conflict":"overlap:4:7"}""");
        Assert.NotNull(flow.Call("accept_proposal", """{"proposal":"p1"}""").Approval);
        Assert.Null(flow.Call("accept_proposal", """{"proposal":"p9"}""").Approval);
    }

    [Fact]
    public async Task CallAsync_uses_the_async_tools_and_reads_the_same_answers()
    {
        var sync = 0;
        var async = 0;
        var flow = new SchedulerToolFlow(
            (name, _) => { sync++; return Proposal; },
            async (name, args, ct) => { async++; await Task.Yield(); return name == "accept_proposal" ? """{"summary":"Waiting.","status":"waiting_for_person","proposal":"p1"}""" : Proposal; });

        var proposed = await flow.CallAsync("propose_level", null);
        Assert.Equal(SchedulerAnswerKind.Proposal, proposed.Answer.Kind);
        Assert.Equal("{}", proposed.Arguments);
        Assert.True(flow.Proposals.ContainsKey("p1"));
        Assert.Same(flow.Proposals["p1"], (await flow.CallAsync("accept_proposal", """{"proposal":"p1"}""")).Approval);
        Assert.Equal((0, 2), (sync, async));

        // Without an async form, CallAsync falls back to the plain one.
        var plain = new SchedulerToolFlow((_, _) => Proposal);
        Assert.Equal(SchedulerAnswerKind.Proposal, (await plain.CallAsync("propose_fit", "{}")).Answer.Kind);
    }
}
