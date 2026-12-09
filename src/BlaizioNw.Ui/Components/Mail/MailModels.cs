// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BlaizioNw.Ui;

/// <summary>A person on a message: a display name (may be empty) and an email address.</summary>
public sealed record MailAddress(string Name, string Email)
{
    /// <summary>The name, or the email when there is no name.</summary>
    public string Display => string.IsNullOrWhiteSpace(Name) ? Email : Name;

    /// <summary>One or two letters for an avatar: "Ingrid Solberg" is "IS", "ops@x.no" is "O".</summary>
    public string Initials
    {
        get
        {
            var source = string.IsNullOrWhiteSpace(Name) ? Email.Split('@')[0] : Name;
            var words = source.Split([' ', '.', '_', '-', '@'], StringSplitOptions.RemoveEmptyEntries);
            return words.Length switch
            {
                0 => "?",
                1 => char.ToUpperInvariant(words[0][0]).ToString(),
                _ => string.Concat(char.ToUpperInvariant(words[0][0]), char.ToUpperInvariant(words[^1][0])),
            };
        }
    }

    /// <summary><c>Name &lt;email&gt;</c>, or the email alone.</summary>
    public override string ToString() => string.IsNullOrWhiteSpace(Name) ? Email : Name + " <" + Email + ">";

    /// <summary>
    /// Reads <c>ingrid@northwind.no</c> or <c>Ingrid Solberg &lt;ingrid@northwind.no&gt;</c>. Null when
    /// the text holds no valid address (<see cref="IsValidEmail"/>).
    /// </summary>
    public static MailAddress? Parse(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0)
        {
            return null;
        }

        var lt = t.LastIndexOf('<');
        if (lt >= 0 && t.EndsWith('>'))
        {
            var email = t.Substring(lt + 1, t.Length - lt - 2).Trim();
            var name = t.Substring(0, lt).Trim().Trim('"').Trim();
            return IsValidEmail(email) ? new MailAddress(name, email) : null;
        }

        return IsValidEmail(t) ? new MailAddress("", t) : null;
    }

    /// <summary>
    /// A practical check, not RFC 5322: one <c>@</c>, a local part and a domain with a dot, no spaces,
    /// no dot at either end of the domain or two in a row.
    /// </summary>
    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > 254)
        {
            return false;
        }

        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1)
        {
            return false;
        }

        foreach (var c in email)
        {
            if (char.IsWhiteSpace(c) || c is '<' or '>' or '(' or ')' or ',' or ';' or ':' or '"' or '[' or ']' or '\\')
            {
                return false;
            }
        }

        var domain = email.Substring(at + 1);
        return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.') && !domain.Contains("..") && !email.StartsWith('.');
    }
}

/// <summary>A label a thread can carry ("Customers", "Urgent"), with the colour of its dot.</summary>
public sealed record MailLabel(string Id, string Name, StatusColor Color = StatusColor.Default);

/// <summary>A file on a message: its name, size in bytes and type.</summary>
public sealed record MailAttachment(string Name, long Size, string ContentType = "")
{
    /// <summary>The picked file, for an attachment added in <see cref="BzMailComposer"/> (to upload it).</summary>
    public BzFile? File { get; init; }

    /// <summary>"240 KB", "1.2 MB".</summary>
    public string SizeText => MailFormat.Size(Size);
}

/// <summary>One message of a thread. The body is Markdown.</summary>
public sealed record MailMessage(
    string Id,
    MailAddress From,
    IReadOnlyList<MailAddress> To,
    IReadOnlyList<MailAddress> Cc,
    DateTimeOffset SentAt,
    string BodyMarkdown,
    IReadOnlyList<MailAttachment> Attachments);

/// <summary>The folders of a mailbox. <see cref="Starred"/> is a view of the starred threads, not a place.</summary>
public enum MailFolder
{
    Inbox,
    Starred,
    Sent,
    Drafts,
    Archive,
    Trash,
}

/// <summary>
/// A conversation: its subject, messages oldest first, label ids, and where it is. Threads are
/// immutable; <see cref="MailboxModel"/> replaces one when it changes.
/// </summary>
public sealed record MailThread(
    string Id,
    string Subject,
    IReadOnlyList<MailMessage> Messages,
    IReadOnlyList<string> Labels,
    bool Unread,
    bool Starred,
    MailFolder Folder)
{
    /// <summary>The newest message (threads always have one).</summary>
    public MailMessage Latest => Messages[^1];

    public DateTimeOffset LastAt => Messages.Count == 0 ? DateTimeOffset.MinValue : Messages[^1].SentAt;

    /// <summary>Everyone who wrote in the thread, first writer first, each once.</summary>
    public IReadOnlyList<MailAddress> Senders =>
        Messages.Select(m => m.From).GroupBy(a => a.Email, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToArray();

    public bool HasAttachments => Messages.Any(m => m.Attachments.Count > 0);
}

/// <summary>How a reply starts: to the sender, to everyone, or forwarded.</summary>
public enum MailReplyKind
{
    Reply,
    ReplyAll,
    Forward,
}

/// <summary>A message being written: what <see cref="BzMailComposer"/> holds and <see cref="MailboxModel.Send"/> takes.</summary>
public sealed record MailDraft
{
    public IReadOnlyList<string> To { get; init; } = [];

    public IReadOnlyList<string> Cc { get; init; } = [];

    public IReadOnlyList<string> Bcc { get; init; } = [];

    public string Subject { get; init; } = "";

    /// <summary>The body as Markdown.</summary>
    public string BodyMarkdown { get; init; } = "";

    public IReadOnlyList<MailAttachment> Attachments { get; init; } = [];

    /// <summary>The thread this answers, if any: the sent message joins it.</summary>
    public string? ThreadId { get; init; }

    /// <summary>The addresses of To, Cc and Bcc that are not valid emails.</summary>
    public IReadOnlyList<string> InvalidAddresses =>
        To.Concat(Cc).Concat(Bcc).Where(a => MailAddress.Parse(a) is null).ToArray();

    /// <summary>Has a recipient and every address is valid.</summary>
    public bool CanSend => To.Count + Cc.Count + Bcc.Count > 0 && InvalidAddresses.Count == 0;

    /// <summary>
    /// A draft that answers <paramref name="thread"/>: "Re:" or "Fwd:" on the subject, the sender (and for
    /// <see cref="MailReplyKind.ReplyAll"/> everyone else but <paramref name="me"/>) as recipients, and for a
    /// forward the last message quoted.
    /// </summary>
    public static MailDraft ReplyTo(MailThread thread, MailReplyKind kind, MailAddress? me = null)
    {
        var last = thread.Latest;
        bool NotMe(MailAddress a) => me is null || !string.Equals(a.Email, me.Email, StringComparison.OrdinalIgnoreCase);
        var subject = thread.Subject;
        if (kind == MailReplyKind.Forward)
        {
            return new MailDraft
            {
                Subject = subject.StartsWith("Fwd:", StringComparison.OrdinalIgnoreCase) ? subject : "Fwd: " + subject,
                BodyMarkdown = "\n\n---\n\n**From:** " + last.From + "  \n**Sent:** " + MailFormat.Full(last.SentAt) + "\n\n" +
                    string.Join("\n", last.BodyMarkdown.Split('\n').Select(l => l.Length == 0 ? ">" : "> " + l)),
                Attachments = last.Attachments,
                ThreadId = thread.Id,
            };
        }

        // Answer the last message that someone else wrote.
        var from = thread.Messages.LastOrDefault(m => NotMe(m.From)) ?? last;
        var to = new List<MailAddress> { NotMe(from.From) ? from.From : from.To.FirstOrDefault() ?? from.From };
        var cc = new List<MailAddress>();
        if (kind == MailReplyKind.ReplyAll)
        {
            foreach (var a in from.To.Concat(from.Cc))
            {
                if (NotMe(a) && !to.Concat(cc).Any(x => string.Equals(x.Email, a.Email, StringComparison.OrdinalIgnoreCase)))
                {
                    cc.Add(a);
                }
            }
        }

        return new MailDraft
        {
            To = to.Select(a => a.ToString()).ToArray(),
            Cc = cc.Select(a => a.ToString()).ToArray(),
            Subject = subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? subject : "Re: " + subject,
            ThreadId = thread.Id,
        };
    }
}

/// <summary>Dates and sizes the way the mail components show them.</summary>
public static class MailFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>"14:05" today, "Tue" within the week, "3 Dec" this year, "3 Dec 2025" before.</summary>
    public static string Short(DateTimeOffset at, DateTimeOffset now)
    {
        if (at.Date == now.Date)
        {
            return at.ToString("HH:mm", Inv);
        }

        var days = (now.Date - at.Date).TotalDays;
        if (days > 0 && days < 7)
        {
            return at.ToString("ddd", Inv);
        }

        return at.Year == now.Year ? at.ToString("d MMM", Inv) : at.ToString("d MMM yyyy", Inv);
    }

    /// <summary>"Tue 3 Dec 2026, 14:05".</summary>
    public static string Full(DateTimeOffset at) => at.ToString("ddd d MMM yyyy, HH:mm", Inv);

    public static string Size(long bytes) => bytes switch
    {
        < 1024 => bytes.ToString(Inv) + " B",
        < 1024 * 1024 => (bytes / 1024).ToString(Inv) + " KB",
        _ => (bytes / (1024.0 * 1024)).ToString("0.0", Inv) + " MB",
    };
}
