using BlaizioNw.Ui;

namespace BlaizioNw.Tests;

public class MailboxModelTests
{
    internal static readonly MailAddress Me = new("Ingrid Solberg", "ingrid@northwind.no");
    internal static readonly MailAddress Maja = new("Maja Lind", "maja@fjordvik.no");
    internal static readonly MailAddress Ola = new("Ola Dahl", "ola@arcticfreight.com");
    internal static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 0, 0, TimeSpan.Zero);

    internal static MailMessage Msg(string id, MailAddress from, string body, int hoursAgo, MailAddress? to = null, MailAddress? cc = null) =>
        new(id, from, [to ?? Me], cc is null ? [] : [cc], Now.AddHours(-hoursAgo), body, []);

    internal static MailboxModel Sample() => new(
        [
            new MailThread("t1", "Invoice INV-1 is overdue", [Msg("m1", Maja, "Please check **INV-1**, NOK 48,250.", 2)], ["customers", "urgent"], true, false, MailFolder.Inbox),
            new MailThread("t2", "Freight rates", [Msg("m2", Ola, "New rates from January.", 30), Msg("m3", Me, "Thanks!", 5, Ola)], ["finance"], false, true, MailFolder.Inbox),
            new MailThread("t3", "Lunch", [Msg("m4", Maja, "Lunch *Friday*?", 1)], [], true, false, MailFolder.Inbox),
            new MailThread("t4", "Old contract", [Msg("m5", Ola, "Signed copy attached.", 200)], ["finance"], false, true, MailFolder.Archive),
            new MailThread("t5", "Spam", [Msg("m6", Ola, "Win a prize", 400)], [], true, false, MailFolder.Trash),
        ],
        [new MailLabel("customers", "Customers", StatusColor.Info), new MailLabel("finance", "Finance", StatusColor.Success), new MailLabel("urgent", "Urgent", StatusColor.Destructive)],
        Me)
    { Clock = () => Now };

    private static string[] Ids(MailboxModel m) => m.Visible.Value.Select(t => t.Id).ToArray();

    [Fact]
    public void Visible_is_the_folder_newest_first()
    {
        var m = Sample();
        Assert.Equal(["t3", "t1", "t2"], Ids(m));

        m.ShowFolder(MailFolder.Archive);
        Assert.Equal(["t4"], Ids(m));

        // Starred is a view of the starred threads in any folder but Trash.
        m.ShowFolder(MailFolder.Starred);
        Assert.Equal(["t2", "t4"], Ids(m));
    }

    [Fact]
    public void Search_matches_every_word_in_subject_people_text_and_labels()
    {
        var m = Sample();
        m.Search.Value = "nok";
        Assert.Equal(["t1"], Ids(m));
        m.Search.Value = "OLA thanks";
        Assert.Equal(["t2"], Ids(m));
        m.Search.Value = "urgent";
        Assert.Equal(["t1"], Ids(m));
        // Markdown marks are not part of the text: "*Friday*" is found as "friday".
        m.Search.Value = "friday";
        Assert.Equal(["t3"], Ids(m));
        m.Search.Value = "nothing-like-this";
        Assert.Empty(Ids(m));
    }

    [Fact]
    public void A_label_narrows_the_folder()
    {
        var m = Sample();
        m.ShowLabel("finance");
        Assert.Equal(["t2"], Ids(m));
        m.ShowLabel("finance");
        Assert.Null(m.Label.Value);
    }

    [Fact]
    public void Unread_counts_per_folder_and_opening_marks_read()
    {
        var m = Sample();
        Assert.Equal(2, m.UnreadCount(MailFolder.Inbox));
        Assert.Equal(1, m.UnreadCount(MailFolder.Trash));
        Assert.Equal(0, m.UnreadCount(MailFolder.Starred));

        m.Open("t1");
        Assert.Equal("t1", m.OpenThreadId.Value);
        Assert.Equal("t1", m.OpenThread.Value?.Id);
        Assert.Equal(1, m.UnreadCount(MailFolder.Inbox));
        Assert.False(m.Find("t1")!.Unread);
    }

    [Fact]
    public void Bulk_actions_apply_to_the_checked_threads()
    {
        var m = Sample();
        var changes = new List<(string, IReadOnlyList<string>)>();
        m.Changed += (a, ids) => changes.Add((a, ids));

        m.ToggleSelectAll();
        Assert.Equal(["t3", "t1", "t2"], m.Selected.Value);
        m.ToggleSelectAll();
        Assert.Empty(m.Selected.Value);

        m.ToggleSelected("t1");
        m.ToggleSelected("t3");
        m.MarkRead(m.Selected.Value);
        Assert.Equal(0, m.UnreadCount(MailFolder.Inbox));
        m.MarkRead(["t3"], read: false);
        Assert.True(m.Find("t3")!.Unread);

        m.ApplyLabel(m.Selected.Value, "finance");
        Assert.Contains("finance", m.Find("t1")!.Labels);
        Assert.Contains("finance", m.Find("t3")!.Labels);
        // Again: every one has it, so it comes off.
        m.ApplyLabel(m.Selected.Value, "finance");
        Assert.DoesNotContain("finance", m.Find("t3")!.Labels);

        m.Open("t1");
        m.Archive(m.Selected.Value);
        Assert.Equal(["t2"], Ids(m));
        Assert.Empty(m.Selected.Value);
        Assert.Null(m.OpenThreadId.Value);
        Assert.Equal(MailFolder.Archive, m.Find("t3")!.Folder);
        Assert.Contains(changes, c => c.Item1 == "move" && c.Item2.Contains("t1"));
    }

    [Fact]
    public void Delete_moves_to_trash_and_deletes_from_trash()
    {
        var m = Sample();
        m.Delete(["t2"]);
        Assert.Equal(MailFolder.Trash, m.Find("t2")!.Folder);
        // Starred threads in the trash leave the Starred view.
        m.ShowFolder(MailFolder.Starred);
        Assert.Equal(["t4"], Ids(m));

        m.ShowFolder(MailFolder.Trash);
        m.Delete(["t5", "t2"]);
        Assert.Null(m.Find("t5"));
        Assert.Null(m.Find("t2"));
        Assert.Empty(Ids(m));
    }

    [Fact]
    public void Star_toggles()
    {
        var m = Sample();
        m.ToggleStar("t1");
        Assert.True(m.Find("t1")!.Starred);
        m.ToggleStar("t1");
        Assert.False(m.Find("t1")!.Starred);
    }

    [Fact]
    public void Send_starts_a_thread_in_sent_or_joins_the_one_it_answers()
    {
        var m = Sample();
        var sent = m.Send(new MailDraft { To = ["Maja Lind <maja@fjordvik.no>"], Cc = ["ola@arcticfreight.com"], Subject = "Hello", BodyMarkdown = "Hi **Maja**" });
        Assert.Equal(MailFolder.Sent, sent.Folder);
        Assert.Equal("Hello", sent.Subject);
        Assert.Equal(Me, sent.Latest.From);
        Assert.Equal("Maja Lind", sent.Latest.To[0].Name);
        Assert.Equal("ola@arcticfreight.com", sent.Latest.Cc[0].Email);
        m.ShowFolder(MailFolder.Sent);
        Assert.Equal([sent.Id], Ids(m));

        var reply = MailDraft.ReplyTo(m.Find("t1")!, MailReplyKind.Reply, Me) with { BodyMarkdown = "Paid today." };
        Assert.Equal("Re: Invoice INV-1 is overdue", reply.Subject);
        Assert.Equal(["Maja Lind <maja@fjordvik.no>"], reply.To);
        var thread = m.Send(reply);
        Assert.Equal("t1", thread.Id);
        Assert.Equal(2, m.Find("t1")!.Messages.Count);
        Assert.Equal(MailFolder.Inbox, m.Find("t1")!.Folder);
    }

    [Fact]
    public void Send_refuses_a_draft_without_valid_recipients()
    {
        var m = Sample();
        Assert.Throws<ArgumentException>(() => m.Send(new MailDraft { Subject = "No one" }));
        var bad = new MailDraft { To = ["maja@fjordvik.no", "not an email"] };
        Assert.False(bad.CanSend);
        Assert.Equal(["not an email"], bad.InvalidAddresses);
        Assert.Throws<ArgumentException>(() => m.Send(bad));
    }

    [Fact]
    public void Reply_all_leaves_me_out_and_forward_quotes_the_message()
    {
        var thread = new MailThread("t", "Plan", [Msg("a", Maja, "Line one\nLine two", 3, Me, Ola)], [], false, false, MailFolder.Inbox);
        var all = MailDraft.ReplyTo(thread, MailReplyKind.ReplyAll, Me);
        Assert.Equal(["Maja Lind <maja@fjordvik.no>"], all.To);
        Assert.Equal(["Ola Dahl <ola@arcticfreight.com>"], all.Cc);

        var fwd = MailDraft.ReplyTo(thread, MailReplyKind.Forward, Me);
        Assert.Equal("Fwd: Plan", fwd.Subject);
        Assert.Empty(fwd.To);
        Assert.Contains("> Line one", fwd.BodyMarkdown);
    }

    [Theory]
    [InlineData("ingrid@northwind.no", true)]
    [InlineData("a.b+c@sub.example.co", true)]
    [InlineData("Ingrid Solberg <ingrid@northwind.no>", true)]
    [InlineData("ingrid@northwind", false)]
    [InlineData("ingrid northwind.no", false)]
    [InlineData("@northwind.no", false)]
    [InlineData("a@b..no", false)]
    [InlineData("", false)]
    public void Addresses_are_checked(string text, bool valid) => Assert.Equal(valid, MailAddress.Parse(text) is not null);

    [Fact]
    public void Initials_and_times()
    {
        Assert.Equal("IS", Me.Initials);
        Assert.Equal("O", new MailAddress("", "ops@northwind.no").Initials);
        Assert.Equal("13:00", MailFormat.Short(Now.AddHours(-2), Now));
        Assert.Equal("Mon", MailFormat.Short(Now.AddDays(-2), Now));
        Assert.Equal("9 Nov", MailFormat.Short(Now.AddDays(-30), Now));
        Assert.Equal("9 Dec 2025", MailFormat.Short(Now.AddYears(-1), Now));
        Assert.Equal("1.5 MB", MailFormat.Size(1_572_864));
    }
}
