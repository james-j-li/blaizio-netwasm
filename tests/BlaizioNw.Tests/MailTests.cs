using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Tests;

public class MailTests
{
    private static string[] Rows(NetWasm.UI.Testing.TestRenderer r) =>
        r.FindAll("[data-slot=mail-row]").Select(e => e.GetAttribute("data-thread") ?? "").ToArray();

    [Fact]
    public void The_list_is_a_listbox_of_options_with_the_open_thread_selected()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailList { Model = m });

        var listbox = r.Find("[role=listbox]");
        Assert.Equal("Conversations", listbox.GetAttribute("aria-label"));
        Assert.Equal("0", listbox.GetAttribute("tabindex"));
        Assert.Equal(["t3", "t1", "t2"], Rows(r));
        Assert.All(r.FindAll("[data-slot=mail-row]"), row => Assert.Equal("option", row.GetAttribute("role")));
        Assert.NotNull(r.Find("[data-thread=t1]").GetAttribute("data-unread"));
        Assert.Null(r.Find("[data-thread=t2]").GetAttribute("data-unread"));
        // The snippet is plain text: no Markdown marks.
        Assert.Equal("Please check INV-1, NOK 48,250.", r.Find("[data-thread=t1] [data-slot=mail-row-snippet]").Text);

        r.Click(r.Find("[data-thread=t1]"));
        Assert.Equal("t1", m.OpenThreadId.Value);
        Assert.Equal("true", r.Find("[data-thread=t1]").GetAttribute("aria-selected"));
        Assert.Equal("false", r.Find("[data-thread=t3]").GetAttribute("aria-selected"));
        Assert.Null(r.Find("[data-thread=t1]").GetAttribute("data-unread"));
    }

    [Fact]
    public void Arrow_keys_move_the_active_row_enter_opens_and_space_checks()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailList { Model = m });
        var listbox = r.Find("[role=listbox]");

        r.KeyDown(listbox, "ArrowDown");
        Assert.Equal(r.Find("[data-thread=t3]").GetAttribute("id"), r.Find("[role=listbox]").GetAttribute("aria-activedescendant"));
        r.KeyDown(listbox, "ArrowDown");
        Assert.NotNull(r.Find("[data-thread=t1]").GetAttribute("data-active"));
        r.KeyDown(listbox, " ");
        Assert.Equal(["t1"], m.Selected.Value);
        r.KeyDown(listbox, "End");
        Assert.NotNull(r.Find("[data-thread=t2]").GetAttribute("data-active"));
        r.KeyDown(listbox, "Enter");
        Assert.Equal("t2", m.OpenThreadId.Value);
        r.KeyDown(listbox, "Home");
        Assert.NotNull(r.Find("[data-thread=t3]").GetAttribute("data-active"));
    }

    [Fact]
    public void Checking_rows_shows_the_bulk_bar_and_its_actions_work()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailList { Model = m });
        Assert.Empty(r.FindAll("[data-slot=mail-bulk-bar]"));
        Assert.Equal("false", r.Find("[data-slot=mail-select-all]").GetAttribute("aria-checked"));

        r.Click(r.Find("[data-thread=t1] [data-slot=mail-row-check]"));
        // The check box does not open the thread.
        Assert.Null(m.OpenThreadId.Value);
        Assert.Equal("true", r.Find("[data-thread=t1] [data-slot=mail-row-check]").GetAttribute("aria-checked"));
        Assert.Equal("mixed", r.Find("[data-slot=mail-select-all]").GetAttribute("aria-checked"));
        Assert.Equal("toolbar", r.Find("[data-slot=mail-bulk-bar]").GetAttribute("role"));
        Assert.Equal("1 selected", r.Find("[data-slot=mail-bulk-count]").Text);

        r.Click(r.Find("[data-slot=mail-select-all]"));
        Assert.Equal("true", r.Find("[data-slot=mail-select-all]").GetAttribute("aria-checked"));
        r.Click(r.Find("[data-slot=mail-bulk-archive]"));
        Assert.Empty(Rows(r));
        Assert.Empty(r.FindAll("[data-slot=mail-bulk-bar]"));
        Assert.NotNull(r.Find("[data-slot=mail-list-empty]"));
    }

    [Fact]
    public void The_star_toggles_without_opening()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailList { Model = m });
        r.Click(r.Find("[data-thread=t1] [data-slot=mail-row-star]"));
        Assert.True(m.Find("t1")!.Starred);
        Assert.Null(m.OpenThreadId.Value);
        Assert.Equal("true", r.Find("[data-thread=t1] [data-slot=mail-row-star]").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void The_mailbox_switches_between_list_and_thread()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailbox { Model = m, OnCompose = () => { } });

        Assert.Equal("list", r.Find("[data-slot=mailbox]").GetAttribute("data-view"));
        Assert.Contains("hidden", r.Find("[data-slot=mailbox-reading-pane]").GetAttribute("class"));
        Assert.DoesNotContain("hidden ", r.Find("[data-slot=mailbox-list-pane]").GetAttribute("class"));
        Assert.NotNull(r.Find("[data-slot=mail-thread-empty]"));
        Assert.Equal("2", r.Find("[data-slot=mailbox-folder][data-folder=inbox] [data-slot=mailbox-folder-count]").Text);

        r.Click(r.Find("[data-thread=t2]"));
        Assert.Equal("thread", r.Find("[data-slot=mailbox]").GetAttribute("data-view"));
        Assert.StartsWith("hidden", r.Find("[data-slot=mailbox-list-pane]").GetAttribute("class"));
        Assert.Equal("Freight rates", r.Find("[data-slot=mail-thread-subject]").Text);
        // The newest message is open, the older one folded.
        Assert.Equal(["closed", "open"], r.FindAll("[data-slot=mail-message]").Select(e => e.GetAttribute("data-state")));
        Assert.Single(r.FindAll("[data-slot=mail-message-body]"));
        r.Click(r.Find("[data-slot=mail-message] [data-slot=mail-message-header]"));
        Assert.Equal(2, r.FindAll("[data-slot=mail-message-body]").Count);

        r.Click(r.Find("[data-slot=mail-thread-back]"));
        Assert.Null(m.OpenThreadId.Value);
        Assert.Equal("list", r.Find("[data-slot=mailbox]").GetAttribute("data-view"));
    }

    [Fact]
    public void A_routed_mailbox_reports_opens_and_follows_the_model()
    {
        var m = MailboxModelTests.Sample();
        var opened = new List<string?>();
        using var r = TestHost.Render(new BzMailbox { Model = m, OnOpenChange = opened.Add });

        r.Click(r.Find("[data-thread=t3]"));
        Assert.Equal(["t3"], opened);
        Assert.Null(m.OpenThreadId.Value);

        // The route opens it.
        m.Open("t3");
        Assert.Equal("Lunch", r.Find("[data-slot=mail-thread-subject]").Text);
        r.Click(r.Find("[data-slot=mail-thread-back]"));
        Assert.Equal(["t3", null], opened);
    }

    [Fact]
    public void Folder_rail_and_chips_switch_folders()
    {
        var m = MailboxModelTests.Sample();
        using var r = TestHost.Render(new BzMailbox { Model = m });
        Assert.Equal("page", r.Find("[data-slot=mailbox-folder][data-folder=inbox]").GetAttribute("aria-current"));

        r.Click(r.Find("[data-slot=mailbox-folder-chip][data-folder=archive]"));
        Assert.Equal(MailFolder.Archive, m.Folder.Value);
        Assert.Equal(["t4"], Rows(r));
        Assert.Equal("true", r.Find("[data-slot=mailbox-folder-chip][data-folder=archive]").GetAttribute("aria-pressed"));

        r.Click(r.Find("[data-slot=mailbox-folder][data-folder=inbox]"));
        r.Click(r.Find("[data-slot=mailbox-label][data-label=urgent]"));
        Assert.Equal(["t1"], Rows(r));
    }

    [Fact]
    public void Thread_actions_and_reply_buttons()
    {
        var m = MailboxModelTests.Sample();
        var replies = new List<MailReplyKind>();
        m.Open("t1");
        using var r = TestHost.Render(new BzMailThread
        {
            Model = m,
            Thread = new Prop<MailThread?>(() => m.OpenThread.Value),
            OnReply = (k, _) => replies.Add(k),
            Actions = new Slot<MailThread>(t => Html.Button(Html.Attr("id", "ai-summary"), "Summarize " + t.Id)),
        });

        Assert.Equal(["customers", "urgent"], r.FindAll("[data-slot=mail-thread-labels] [data-slot=mail-label]").Select(e => e.GetAttribute("data-label")));
        Assert.Equal("Summarize t1", r.Find("#ai-summary").Text);
        r.Click(r.Find("[data-slot=mail-reply]"));
        r.Click(r.Find("[data-slot=mail-reply-all]"));
        r.Click(r.Find("[data-slot=mail-forward]"));
        Assert.Equal([MailReplyKind.Reply, MailReplyKind.ReplyAll, MailReplyKind.Forward], replies);

        r.Click(r.Find("[data-slot=mail-thread-star]"));
        Assert.True(m.Find("t1")!.Starred);
        Assert.Equal("true", r.Find("[data-slot=mail-thread-star]").GetAttribute("aria-pressed"));
        r.Click(r.Find("[data-slot=mail-thread-archive]"));
        Assert.Null(m.OpenThreadId.Value);
        Assert.NotNull(r.Find("[data-slot=mail-thread-empty]"));
    }

    [Fact]
    public void The_composer_marks_bad_addresses_and_sends_a_draft()
    {
        MailDraft? sent = null;
        var composer = new BzMailComposer { OnSend = d => sent = d, Initial = new MailDraft { Subject = "Hello" } };
        using var r = TestHost.Render(composer);

        Assert.Equal("Hello", composer.Subject.Value);
        composer.To.Value = ["maja@fjordvik.no", "not-an-email"];
        Assert.Single(r.FindAll("[data-slot=mail-composer-to] [data-invalid]"));
        Assert.Contains("not-an-email", r.Find("[data-slot=mail-composer-errors]").Text);
        Assert.NotNull(r.Find("[data-slot=mail-composer-send]").GetAttribute("disabled"));

        composer.To.Value = ["maja@fjordvik.no"];
        composer.Body.Value = "Hi **Maja**";
        Assert.Null(r.Find("[data-slot=mail-composer-send]").GetAttribute("disabled"));
        r.Click(r.Find("[data-slot=mail-composer-send]"));
        Assert.NotNull(sent);
        Assert.Equal(["maja@fjordvik.no"], sent!.To);
        Assert.Equal("Hi **Maja**", sent.BodyMarkdown);

        // Cc and Bcc show on request.
        Assert.Empty(r.FindAll("[data-slot=mail-composer-cc]"));
        r.Click(r.Find("[data-slot=mail-composer-show-cc]"));
        Assert.NotNull(r.Find("[data-slot=mail-composer-cc]"));
        Assert.NotNull(r.Find("[data-slot=mail-composer-bcc]"));

        r.Click(r.Find("[data-slot=mail-composer-discard]"));
        Assert.Empty(composer.To.Value);
        Assert.Equal("", composer.Subject.Value);
    }

    [Fact]
    public void The_composer_asks_for_a_recipient()
    {
        MailDraft? sent = null;
        using var r = TestHost.Render(new BzMailComposer { OnSend = d => sent = d });
        r.Click(r.Find("[data-slot=mail-composer-send]"));
        Assert.Null(sent);
        Assert.Equal("Add at least one recipient.", r.Find("[data-slot=mail-composer-errors]").Text);
    }
}
