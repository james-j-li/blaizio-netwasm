using System.Globalization;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;
using static Site.ErpUi;

namespace Site;

/// <summary>
/// /examples/erp/mail and /mail/{id}: Northwind's finance mailbox, about forty threads with the example's
/// customers and vendors. The open thread is in the URL, so the browser's Back closes it on a phone. The
/// composer opens in a dialog (a full-height sheet on a phone); the assistant summarizes a thread and drafts
/// a reply that streams into the composer's editor. The mailbox lives for the whole visit.
/// </summary>
internal static class ErpMailPage
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static readonly MailAddress Me = new("Ingrid Solberg", "ingrid@northwind.no");

    /// <summary>"Now" for the mailbox: 9 December 2026, 15:00 in Oslo.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 0, 0, TimeSpan.FromHours(1));

    private static readonly MailLabel[] Labels =
    [
        new("customers", "Customers", StatusColor.Info),
        new("vendors", "Vendors", StatusColor.Warning),
        new("overdue", "Overdue", StatusColor.Destructive),
        new("close", "Month close", StatusColor.Success),
    ];

    private static readonly string[] Contacts = ["Maja Lind", "Erik Haugen", "Lea Strand", "Noah Vik", "Sara Nilsen", "Ola Dahl", "Emma Foss", "Jonas Moe", "Nora Bakke", "Lars Eide"];

    /// <summary>A party's accounts address: accounts@ and its name without spaces or the company form.</summary>
    public static string AddressOf(ErpParty party, bool vendor)
    {
        var name = party.Name;
        foreach (var form in new[] { " Handel AS", " Gruppen AS", " Engros AS", " AS", " Ltd", " GmbH", " AB", " ApS" })
        {
            if (name.EndsWith(form, StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - form.Length);
                break;
            }
        }

        var slug = new string(name.ToLowerInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        return (vendor ? "billing@" : "accounts@") + slug + (vendor ? ".com" : ".no");
    }

    private static MailAddress Person(ErpParty party, int k, bool vendor)
    {
        var who = Contacts[(party.Index + k) % Contacts.Length];
        var email = AddressOf(party, vendor);
        return new MailAddress(who, who.Split(' ')[0].ToLowerInvariant() + email.Substring(email.IndexOf('@', StringComparison.Ordinal)));
    }

    private static MailThread[] BuildThreads()
    {
        var overdue = ErpData.Invoices.Where(i => i.Status == "Overdue").OrderByDescending(i => i.DaysOverdue).Take(12).ToArray();
        var list = new List<MailThread>();
        for (var k = 0; k < 40; k++)
        {
            var at = Now.AddMinutes(-(k * 211 + 17 + k % 7 * 29));
            var vendor = k % 3 == 2;
            string subject, body;
            string[] labels;
            MailAddress from;
            if (vendor)
            {
                var v = ErpData.Vendors[k * 7 % ErpData.Vendors.Length];
                from = Person(v, k, true);
                (subject, body) = (k / 3 % 4) switch
                {
                    0 => ("Invoice " + (88_100 + k).ToString(Inv) + " from " + v.Name,
                        "Hello,\n\nPlease find our invoice for November attached, **NOK " + (42_000 + k * 3_175).ToString("N0", Inv) + "** due in 30 days.\n\nBest regards,\n" + from.Name),
                    1 => ("Price change from 1 January",
                        "Dear Northwind,\n\nFrom **1 January** our prices rise by " + (2 + k % 4).ToString(Inv) + ".5% because of higher freight and energy costs.\n\n| Item | Now | From 1 Jan |\n| --- | ---: | ---: |\n| Pallet freight | 1,420 | 1,475 |\n| Cold storage, week | 860 | 890 |\n\nKind regards,\n" + from.Name),
                    2 => ("Delivery delayed to week 51",
                        "Hi Ingrid,\n\nThe shipment on order PO-" + (4_400 + k).ToString(Inv) + " is delayed by about a week. We will credit the express freight.\n\n" + from.Name),
                    _ => ("Contract renewal for 2027",
                        "Ingrid,\n\nOur agreement runs out on 31 December. We propose the same terms with a 2% volume discount above NOK 2M.\n\n" + from.Name),
                };
                labels = ["vendors"];
            }
            else
            {
                var inv = overdue[k % overdue.Length];
                var c = k % 2 == 0 ? inv.CustomerParty : ErpData.Customers[k * 13 % ErpData.Customers.Length];
                from = Person(c, k, false);
                (subject, body, labels) = (k % 4) switch
                {
                    0 => ("Re: Invoice " + inv.Number,
                        "Hi,\n\nWe have received your reminder for **" + inv.Number + "** (" + ErpData.Nok(inv.Amount) + "). The payment is in our next run, on Friday.\n\n" + from.Name,
                        new[] { "customers", "overdue" }),
                    1 => ("Order for week 51",
                        "Hello Jonas,\n\nWe would like to order:\n\n- 40 pallets of Fjord Roast\n- 12 cases of oat milk\n\nDelivery to our " + c.City + " warehouse, please.\n\n" + from.Name,
                        new[] { "customers" }),
                    2 => ("Credit note for damaged goods",
                        "Hello,\n\nThree cartons arrived damaged; photos attached. Could you issue a credit note for **NOK " + (2_400 + k * 113).ToString("N0", Inv) + "**?\n\n" + from.Name,
                        new[] { "customers" }),
                    _ => ("Remittance advice",
                        "Dear Northwind,\n\nToday we paid the following invoices:\n\n| Invoice | Amount |\n| --- | ---: |\n| " + inv.Number + " | " + ErpData.Nok(inv.Amount) + " |\n\nRegards,\n" + from.Name,
                        new[] { "customers" }),
                };
            }

            if (k % 10 == 4)
            {
                labels = [.. labels, "close"];
            }

            var messages = new List<MailMessage>
            {
                new($"e{k}-1", from, [Me], [], at.AddHours(-(k % 3) * 4), body,
                    k % 4 == 2 ? [new MailAttachment(vendor ? "invoice.pdf" : "photos.zip", 184_000 + k * 1_310, vendor ? "application/pdf" : "application/zip")] : []),
            };
            if (k % 5 == 1)
            {
                messages.Add(new($"e{k}-2", Me, [from], [], at.AddHours(-(k % 3) * 4 + 1), "Thank you, I will look into it today.\n\nIngrid", []));
                messages.Add(new($"e{k}-3", from, [Me], [], at, "Great, thank you!", []));
            }

            list.Add(new MailThread($"t{(k + 1).ToString(Inv)}", subject, messages, labels,
                Unread: k < 9 && k % 4 != 3, Starred: k % 6 == 1, Folder: k % 13 == 12 ? MailFolder.Archive : MailFolder.Inbox));
        }

        return [.. list];
    }

    private static MailboxModel? _model;

    /// <summary>The mailbox, for the whole visit.</summary>
    public static MailboxModel Model => _model ??= new MailboxModel(BuildThreads(), Labels, Me) { Clock = () => Now };

    // The assistant opens the composer with a draft: at once when the page is showing, else when it is built.
    private static Action<MailDraft, bool>? _compose;
    private static MailDraft? _pending;

    /// <summary>Closes the assistant and opens the composer with <paramref name="draft"/> on the Mail page.</summary>
    public static void ComposeFromAssistant(MailDraft draft)
    {
        ErpAssistant.Open.Value = false;
        if (_compose is { } compose)
        {
            // After the panel has closed, so the dialog takes the focus.
            Timers.After(300, () => compose(draft, false));
        }
        else
        {
            _pending = draft;
            BzNav.Go(ErpExample.P("mail"));
        }
    }

    private static bool Wide() => BrowserReadings.MatchMedia?.Invoke("(min-width: 768px)") ?? true;

    public static Node Build()
    {
        var mail = Model;
        var dialogOpen = new Signal<bool>(false);
        var sheetOpen = new Signal<bool>(false);
        var draft = new Signal<MailDraft>(new MailDraft());
        var composeKey = new Signal<int>(0);
        var status = new Signal<string>("");
        var drafting = new Signal<bool>(false);
        BzMailComposer? composer = null;
        CancellationTokenSource? run = null;

        void Compose(MailDraft d, bool aiDraft)
        {
            run?.Cancel();
            draft.Value = d;
            composeKey.Value++;
            if (Wide())
            {
                dialogOpen.Value = true;
            }
            else
            {
                sheetOpen.Value = true;
            }

            if (aiDraft && mail.Find(d.ThreadId ?? "") is { } t)
            {
                DraftReply(t);
            }
        }

        // The scripted reply, typed into the composer's editor piece by piece.
        void DraftReply(MailThread t) => Draft(ct => ErpAi.Write(ErpAi.ReplyDraft(t), p => composer?.Editor.AppendText(p), ct, firstDelay: 900));

        // A new message has no thread to answer: a short opening, typed the same way.
        void DraftNew() => Draft(ct => ErpAi.Write("Hello,\n\nA short note from Northwind's finance team about your account. ", p => composer?.Editor.AppendText(p), ct, 100));

        void Draft(Func<CancellationToken, Task> work)
        {
            run?.Cancel();
            var cts = run = new CancellationTokenSource();
            drafting.Value = true;
            _ = ErpAi.Run(work, cts.Token, () =>
            {
                composer?.Editor.Flush();
                if (run == cts)
                {
                    drafting.Value = false;
                }
            });
        }

        void Close()
        {
            run?.Cancel();
            drafting.Value = false;
            dialogOpen.Value = false;
            sheetOpen.Value = false;
        }

        _compose = Compose;
        OnCleanup(() =>
        {
            _compose = null;
            run?.Cancel();
        });
        if (_pending is { } pending)
        {
            _pending = null;
            Timers.After(150, () => Compose(pending, false));
        }

        // A new composer each time it opens, with the draft it was opened for.
        Node Composer() => Div(Class("contents"), Each(() => new[] { composeKey.Value }, k => k, _ => (composer = new BzMailComposer
        {
            Initial = draft.Peek(),
            Attributes = [Id("erp-mail-composer")],
            OnSend = d =>
            {
                var sent = mail.Send(d);
                status.Value = "Sent: " + sent.Subject;
                Close();
            },
            OnSaveDraft = d =>
            {
                mail.SaveDraft(d);
                status.Value = "Draft saved";
                Close();
            },
            OnDiscard = Close,
            ToolbarExtra = new Slot(() => new BzButton
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Disabled = new Prop<bool>(() => drafting.Value),
                Attributes = [Id("erp-mail-ai-draft"), Class("pointer-coarse:h-11")],
                OnClick = () =>
                {
                    if (mail.Find(composer?.ThreadId.Peek() ?? "") is { } t)
                    {
                        DraftReply(t);
                    }
                    else
                    {
                        DraftNew();
                    }
                },
                ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, "Draft with AI" }),
            }),
            Footer = new Slot(() => When(() => drafting.Value, () => new BzThinking { Label = "Drafting a reply (scripted)", Attributes = [Id("erp-mail-drafting")] }.Render())),
        }).Render()));

        Content Title() => Text(() => draft.Value.ThreadId is null ? "New message" : draft.Value.Subject);

        return Div(Class("contents"),
            Header("Mail",
                "The finance team's mailbox: replies from customers about overdue invoices, orders, credit notes, and invoices and price changes " +
                "from vendors. Search, check threads to act on several at once, star or archive them; open one to read it as Markdown. " +
                "The assistant is scripted (no model): on a thread, Summarize opens it with a summary, and Draft reply types a first draft into the composer.",
                actions: new Slot(() => new BzButton
                {
                    Size = ButtonSize.Sm,
                    Attributes = [Id("erp-mail-compose"), Class("pointer-coarse:h-11")],
                    OnClick = () => Compose(new MailDraft(), false),
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Pencil }, "Compose" }),
                })),
            P(Id("erp-mail-status"), Attr("aria-live", "polite"), Class("m-0 text-sm text-muted-foreground empty:hidden"), Text(() => status.Value)),
            // The route opens the thread; the mailbox navigates instead of opening, so Back closes it.
            Routes(
                () => Span(Class("hidden")),
                Route("/", _ =>
                {
                    mail.Open(null);
                    return Span(Class("hidden"));
                }),
                Route("/{id}", p =>
                {
                    mail.Open(p.Get("id"));
                    return Span(Class("hidden"));
                })),
            new BzMailbox
            {
                Model = mail,
                Title = "Finance inbox",
                OnOpenChange = id => BzNav.Go(ErpExample.P(id is null ? "mail" : "mail/" + id)),
                OnCompose = () => Compose(new MailDraft(), false),
                OnReply = (kind, thread) => Compose(MailDraft.ReplyTo(thread, kind, Me), false),
                ThreadActions = new Slot<MailThread>(t => Div(Class("flex flex-wrap gap-2"),
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("erp-mail-summarize"), Class("pointer-coarse:h-11")],
                        OnClick = () =>
                        {
                            ErpAi.Thread = t;
                            ErpAssistant.Ask(ErpAi.SummarizeThread);
                        },
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Sparkles }, "Summarize thread" }),
                    },
                    new BzButton
                    {
                        Variant = ButtonVariant.Outline,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("erp-mail-draft-reply"), Class("pointer-coarse:h-11")],
                        OnClick = () => Compose(MailDraft.ReplyTo(t, MailReplyKind.Reply, Me), true),
                        ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Reply }, "Draft reply" }),
                    })),
                Attributes = [Id("erp-mailbox"), Class("h-[calc(100dvh-12rem)] min-h-[32rem] md:h-[42rem]")],
            },
            Caption("Times are relative to 9 December 2026, 15:00. Sending puts a message in Sent and on its thread; nothing leaves your browser. " +
                "Below 48rem the list and the open thread take turns, and Back (the button, or the browser's) returns to the list."),
            new BzDialog
            {
                Open = dialogOpen,
                ChildContent = new Slot(() => new BzDialogContent
                {
                    Attributes = [Id("erp-mail-dialog"), Class("w-[calc(100%-2rem)]! max-w-2xl!")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDialogHeader { ChildContent = new Slot(() => new BzDialogTitle { ChildContent = new Slot(() => Title()) }) },
                        Composer(),
                    }),
                }),
            },
            new BzSheet
            {
                Open = sheetOpen,
                ChildContent = new Slot(() => new BzSheetContent
                {
                    Side = PanelSide.Bottom,
                    Attributes = [Id("erp-mail-sheet"), Class("h-dvh! max-h-dvh! overflow-y-auto px-4 pb-4")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSheetHeader { Attributes = [Class("px-0 pe-12")], ChildContent = new Slot(() => new BzSheetTitle { ChildContent = new Slot(() => Title()) }) },
                        Composer(),
                    }),
                }),
            });
    }
}
