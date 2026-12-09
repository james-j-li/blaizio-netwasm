using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ToolCallSection
{
    public const string Title = "Tool call";

    public static Node Build()
    {
        var started = DateTimeOffset.UtcNow;

        // Outside BzChat, a part is the state: update its signals and the card follows.
        var running = new ToolCallPart("call-1", "search_docs", "{\"query\": \"signals\"}", started);
        var done = new ToolCallPart("call-2", "read_file", "{\"path\": \"Program.cs\"}", started);
        done.Result.Value = "var builder = WebApplication.CreateBuilder(args);\nvar app = builder.Build();\napp.Run();";
        done.EndedAt.Value = started.AddMilliseconds(640);
        done.Status.Value = ToolCallStatus.Done;
        var failed = new ToolCallPart("call-3", "run_tests", "{\"filter\": \"Chat\"}", started);
        failed.Result.Value = "error: the test host exited with code 1";
        failed.EndedAt.Value = started.AddSeconds(3.2);
        failed.Status.Value = ToolCallStatus.Error;
        // Stopped by the person (neutral, not a failure), and one that never ran (its approval was rejected).
        var stopped = new ToolCallPart("call-4", "crawl_site", "{\"url\": \"https://example.com\"}", started);
        stopped.EndedAt.Value = started.AddSeconds(1.4);
        stopped.Status.Value = ToolCallStatus.Cancelled;
        var skipped = new ToolCallPart("call-5", "send_email", "{\"to\": \"team@example.com\"}", started);
        skipped.EndedAt.Value = started.AddSeconds(2.1);
        skipped.Status.Value = ToolCallStatus.Skipped;

        var approval = new ApprovalPart("approve-1", "Delete 3 draft posts?", "drafts/launch.md, drafts/notes.md, drafts/old.md");
        var answer = new Signal<string>("");

        return Div(Style("display:flex;flex-direction:column;gap:.75rem;width:32rem;max-width:100%"),
            new BzToolCall { Part = running, Attributes = [Id("tool-running")] },
            new BzToolCall { Part = done, DefaultOpen = true, Attributes = [Id("tool-done")] },
            new BzToolCall { Part = failed, Attributes = [Id("tool-failed")] },
            new BzToolCall { Part = stopped, Attributes = [Id("tool-stopped")] },
            new BzToolCall { Part = skipped, Attributes = [Id("tool-skipped")] },
            new BzApproval
            {
                Part = approval,
                Attributes = [Id("approval-demo")],
                OnAnswer = yes =>
                {
                    approval.State.Value = yes ? ApprovalState.Approved : ApprovalState.Rejected;
                    answer.Value = yes ? "Approved." : "Rejected.";
                },
            },
            Div(Style("display:flex;align-items:center;gap:.5rem"),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Id("tool-finish")],
                    OnClick = () =>
                    {
                        running.Result.Value = "3 pages match: Signals, Effects, Resources.";
                        running.EndedAt.Value = DateTimeOffset.UtcNow;
                        running.Status.Value = ToolCallStatus.Done;
                    },
                    ChildContent = new Slot(() => "Finish the search"),
                },
                Span(Attr("id", "approval-answer"), Class("text-sm text-muted-foreground"), Text(() => answer.Value))));
    }
}
