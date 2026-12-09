// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI.Reactive;

namespace BlaizioNw.Ui;

/// <summary>
/// A mailbox's state, apart from any view: the threads, the folder, label and search that pick the
/// visible ones, the checked threads and the open one, and the actions on them. <see cref="BzMailbox"/>,
/// <see cref="BzMailList"/> and <see cref="BzMailThread"/> render it; an app loads threads into it and
/// mirrors the actions to its server (or listens to <see cref="Changed"/>). Every member is plain C# and
/// testable without a browser.
/// </summary>
public sealed class MailboxModel
{
    private readonly Dictionary<string, string> _plain = new(StringComparer.Ordinal);
    private int _sent;

    public MailboxModel(IEnumerable<MailThread>? threads = null, IEnumerable<MailLabel>? labels = null, MailAddress? me = null)
    {
        Threads = new Signal<IReadOnlyList<MailThread>>((threads ?? []).ToArray());
        Labels = (labels ?? []).ToArray();
        Me = me ?? new MailAddress("Me", "me@example.com");
        Visible = new Computed<IReadOnlyList<MailThread>>(() => Filter(Threads.Value, Folder.Value, Label.Value, Search.Value));
        OpenThread = new Computed<MailThread?>(() => OpenThreadId.Value is { } id ? Threads.Value.FirstOrDefault(t => t.Id == id) : null);
    }

    /// <summary>Every thread, in any folder.</summary>
    public Signal<IReadOnlyList<MailThread>> Threads { get; }

    /// <summary>The labels threads may carry, in the order the folder rail lists them.</summary>
    public IReadOnlyList<MailLabel> Labels { get; }

    /// <summary>Whose mailbox it is: the sender of <see cref="Send"/>, left out of Reply all.</summary>
    public MailAddress Me { get; }

    public Signal<MailFolder> Folder { get; } = new(MailFolder.Inbox);

    /// <summary>A label id: only threads with it show. Null shows all.</summary>
    public Signal<string?> Label { get; } = new(null);

    /// <summary>Words that every visible thread contains (subject, people, text, labels).</summary>
    public Signal<string> Search { get; } = new("");

    /// <summary>The ids of the checked threads, for the bulk actions.</summary>
    public Signal<IReadOnlyList<string>> Selected { get; } = new(Array.Empty<string>());

    /// <summary>The thread in the reading pane. Bind it to a route so the browser's Back closes it.</summary>
    public Signal<string?> OpenThreadId { get; } = new(null);

    /// <summary>The threads of the folder that match the label and the search, newest first.</summary>
    public Computed<IReadOnlyList<MailThread>> Visible { get; }

    /// <summary>The visible threads now, without tracking (for event handlers).</summary>
    public IReadOnlyList<MailThread> VisibleNow() => Filter(Threads.Peek(), Folder.Peek(), Label.Peek(), Search.Peek());

    /// <summary>The thread <see cref="OpenThreadId"/> names, if it exists.</summary>
    public Computed<MailThread?> OpenThread { get; }

    /// <summary>When it is "now", for the list's times. Fixed in tests and demos.</summary>
    public Func<DateTimeOffset> Clock { get; set; } = () => DateTimeOffset.Now;

    /// <summary>Called after an action changes threads (with their ids), to save the change elsewhere.</summary>
    public event Action<string, IReadOnlyList<string>>? Changed;

    /// <summary>How many unread threads a folder holds (tracked).</summary>
    public int UnreadCount(MailFolder folder) => Threads.Value.Count(t => t.Unread && InFolder(t, folder));

    /// <summary>A thread by id (not tracked: for actions).</summary>
    public MailThread? Find(string id) => Threads.Peek().FirstOrDefault(t => t.Id == id);

    /// <summary>A thread by id (tracked: for what a view shows).</summary>
    public MailThread? Get(string id) => Threads.Value.FirstOrDefault(t => t.Id == id);

    public MailLabel? FindLabel(string id) => Labels.FirstOrDefault(l => l.Id == id);

    /// <summary>A message's text without Markdown, for previews and the search (kept per message).</summary>
    public string PlainText(MailMessage message)
    {
        if (!_plain.TryGetValue(message.Id, out var text))
        {
            text = Markdown.ToPlainText(message.BodyMarkdown).Replace('\n', ' ').Trim();
            _plain[message.Id] = text;
        }

        return text;
    }

    /// <summary>The start of the newest message's text.</summary>
    public string Snippet(MailThread thread)
    {
        var text = PlainText(thread.Latest);
        return text.Length > 140 ? text.Substring(0, 140) : text;
    }

    // ---- folders, opening, selection ---------------------------------------------------------------

    public static bool InFolder(MailThread t, MailFolder folder) => folder == MailFolder.Starred
        ? t.Starred && t.Folder != MailFolder.Trash
        : t.Folder == folder;

    /// <summary>Shows a folder: clears the label, the checks and the open thread.</summary>
    public void ShowFolder(MailFolder folder)
    {
        Folder.Value = folder;
        Label.Value = null;
        Selected.Value = [];
    }

    /// <summary>Shows a label's threads (in the current folder), or all with null.</summary>
    public void ShowLabel(string? labelId)
    {
        Label.Value = Label.Peek() == labelId ? null : labelId;
        Selected.Value = [];
    }

    /// <summary>Opens a thread in the reading pane and marks it read. Null closes it.</summary>
    public void Open(string? id)
    {
        OpenThreadId.Value = id;
        if (id is not null && Find(id) is { Unread: true })
        {
            MarkRead([id]);
        }
    }

    public bool IsSelected(string id) => Selected.Value.Contains(id);

    public void ToggleSelected(string id)
    {
        var s = Selected.Peek();
        Selected.Value = s.Contains(id) ? s.Where(x => x != id).ToArray() : [.. s, id];
    }

    /// <summary>Checks every visible thread, or none when they all are.</summary>
    public void ToggleSelectAll()
    {
        var visible = VisibleNow().Select(t => t.Id).ToArray();
        Selected.Value = visible.Length > 0 && visible.All(Selected.Peek().Contains) ? [] : visible;
    }

    public void ClearSelection() => Selected.Value = [];

    // ---- actions ------------------------------------------------------------------------------------

    /// <summary>Marks threads read (or unread).</summary>
    public void MarkRead(IEnumerable<string> ids, bool read = true) =>
        Update("read", ids, t => t.Unread == !read ? t : t with { Unread = !read });

    public void ToggleStar(string id) => Update("star", [id], t => t with { Starred = !t.Starred });

    /// <summary>Moves threads to Archive. Clears them from the checks and closes the open one if it went.</summary>
    public void Archive(IEnumerable<string> ids) => MoveTo(ids, MailFolder.Archive);

    /// <summary>Moves threads to Trash; threads already in Trash are deleted for good.</summary>
    public void Delete(IEnumerable<string> ids)
    {
        var list = ids.ToArray();
        var gone = Threads.Peek().Where(t => list.Contains(t.Id) && t.Folder == MailFolder.Trash).Select(t => t.Id).ToArray();
        if (gone.Length > 0)
        {
            Threads.Value = Threads.Peek().Where(t => !gone.Contains(t.Id)).ToArray();
            Forget(gone);
            Changed?.Invoke("delete", gone);
        }

        MoveTo(list.Except(gone), MailFolder.Trash);
    }

    /// <summary>Moves threads to a folder (Starred is not a place: use <see cref="ToggleStar"/>).</summary>
    public void MoveTo(IEnumerable<string> ids, MailFolder folder)
    {
        if (folder == MailFolder.Starred)
        {
            throw new ArgumentException("Starred is a view, not a folder.", nameof(folder));
        }

        var list = ids.ToArray();
        Update("move", list, t => t with { Folder = folder });
        if (Folder.Peek() != folder)
        {
            Forget(list);
        }
    }

    /// <summary>Adds a label to threads, or takes it off when every one of them has it.</summary>
    public void ApplyLabel(IEnumerable<string> ids, string labelId)
    {
        var list = ids.ToArray();
        var all = list.Length > 0 && list.All(id => Find(id)?.Labels.Contains(labelId) == true);
        Update("label", list, t => all
            ? t with { Labels = t.Labels.Where(l => l != labelId).ToArray() }
            : t.Labels.Contains(labelId) ? t : t with { Labels = [.. t.Labels, labelId] });
    }

    /// <summary>
    /// Sends a draft from <see cref="Me"/>: the message joins its thread (<see cref="MailDraft.ThreadId"/>)
    /// or starts one in Sent. Returns the thread. Throws when the draft has no valid recipient.
    /// </summary>
    public MailThread Send(MailDraft draft)
    {
        if (!draft.CanSend)
        {
            throw new ArgumentException(draft.InvalidAddresses.Count > 0
                ? "Not an email address: " + string.Join(", ", draft.InvalidAddresses)
                : "A message needs a recipient.", nameof(draft));
        }

        _sent++;
        var message = new MailMessage(
            "sent-" + _sent + "-" + Clock().ToUnixTimeMilliseconds(),
            Me,
            draft.To.Select(a => MailAddress.Parse(a)!).ToArray(),
            draft.Cc.Concat(draft.Bcc).Select(a => MailAddress.Parse(a)!).ToArray(),
            Clock(),
            draft.BodyMarkdown,
            draft.Attachments);

        var threads = Threads.Peek();
        if (draft.ThreadId is { } id && threads.FirstOrDefault(t => t.Id == id) is { } existing)
        {
            var updated = existing with { Messages = [.. existing.Messages, message] };
            Threads.Value = threads.Select(t => t.Id == id ? updated : t).ToArray();
            Changed?.Invoke("send", [id]);
            return updated;
        }

        var thread = new MailThread("thread-" + message.Id, draft.Subject.Trim().Length == 0 ? "(no subject)" : draft.Subject.Trim(), [message], [], false, false, MailFolder.Sent);
        Threads.Value = [thread, .. threads];
        Changed?.Invoke("send", [thread.Id]);
        return thread;
    }

    /// <summary>Saves a draft in Drafts (replacing the one with the same thread id). Returns its thread.</summary>
    public MailThread SaveDraft(MailDraft draft, string? draftId = null)
    {
        var id = draftId ?? "draft-" + (++_sent) + "-" + Clock().ToUnixTimeMilliseconds();
        var message = new MailMessage(id + "-m", Me,
            draft.To.Select(a => MailAddress.Parse(a) ?? new MailAddress("", a)).ToArray(),
            draft.Cc.Select(a => MailAddress.Parse(a) ?? new MailAddress("", a)).ToArray(),
            Clock(), draft.BodyMarkdown, draft.Attachments);
        var thread = new MailThread(id, draft.Subject.Trim().Length == 0 ? "(no subject)" : draft.Subject.Trim(), [message], [], false, false, MailFolder.Drafts);
        _plain.Remove(message.Id);
        var threads = Threads.Peek();
        Threads.Value = threads.Any(t => t.Id == id) ? threads.Select(t => t.Id == id ? thread : t).ToArray() : [thread, .. threads];
        Changed?.Invoke("draft", [id]);
        return thread;
    }

    // ---- internals ----------------------------------------------------------------------------------

    private void Update(string action, IEnumerable<string> ids, Func<MailThread, MailThread> change)
    {
        var set = new HashSet<string>(ids, StringComparer.Ordinal);
        if (set.Count == 0)
        {
            return;
        }

        var changed = new List<string>();
        var next = Threads.Peek().Select(t =>
        {
            if (!set.Contains(t.Id))
            {
                return t;
            }

            var n = change(t);
            if (!ReferenceEquals(n, t))
            {
                changed.Add(t.Id);
            }

            return n;
        }).ToArray();
        if (changed.Count > 0)
        {
            Threads.Value = next;
            Changed?.Invoke(action, changed);
        }
    }

    // Threads that left the view are no longer checked or open.
    private void Forget(IReadOnlyCollection<string> ids)
    {
        if (Selected.Peek().Any(ids.Contains))
        {
            Selected.Value = Selected.Peek().Where(s => !ids.Contains(s)).ToArray();
        }

        if (OpenThreadId.Peek() is { } open && ids.Contains(open))
        {
            OpenThreadId.Value = null;
        }
    }

    private IReadOnlyList<MailThread> Filter(IReadOnlyList<MailThread> threads, MailFolder folder, string? label, string search)
    {
        var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = new List<MailThread>();
        foreach (var t in threads)
        {
            if (InFolder(t, folder) && (label is null || t.Labels.Contains(label)) && (words.Length == 0 || words.All(w => Matches(t, w))))
            {
                list.Add(t);
            }
        }

        list.Sort((a, b) => b.LastAt.CompareTo(a.LastAt));
        return list;
    }

    private bool Matches(MailThread t, string word)
    {
        bool Has(string? s) => s is not null && s.Contains(word, StringComparison.OrdinalIgnoreCase);
        if (Has(t.Subject) || t.Labels.Any(l => Has(FindLabel(l)?.Name)))
        {
            return true;
        }

        foreach (var m in t.Messages)
        {
            if (Has(m.From.Name) || Has(m.From.Email) || m.To.Any(a => Has(a.Name) || Has(a.Email)) || Has(PlainText(m)) || m.Attachments.Any(a => Has(a.Name)))
            {
                return true;
            }
        }

        return false;
    }
}
