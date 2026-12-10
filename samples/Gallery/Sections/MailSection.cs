using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class MailSection
{
    public const string Title = "Mail";

    private static readonly MailAddress Me = new("Ingrid Solberg", "ingrid@northwind.no");

    private static readonly MailLabel[] Labels =
    [
        new("customers", "Customers", StatusColor.Info),
        new("finance", "Finance", StatusColor.Success),
        new("urgent", "Urgent", StatusColor.Destructive),
        new("team", "Team", StatusColor.Warning),
    ];

    // "Now" for the demo, so the times read the same on every visit.
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 15, 0, 0, TimeSpan.FromHours(1));

    private static readonly MailAddress[] People =
    [
        new("Jonas Berg", "jonas@northwind.no"),
        new("Maja Lind", "maja.lind@fjordvik.no"),
        new("Erik Haugen", "erik@polarhandel.no"),
        new("Sara Nilsen", "sara@nilsen-revisjon.no"),
        new("Ola Dahl", "ola.dahl@arcticfreight.com"),
        new("Lea Strand", "lea@sundland.no"),
        new("Noah Vik", "noah.vik@globalsupply.de"),
        new("Emma Foss", "emma@northwind.no"),
    ];

    private static readonly (string Subject, string Body, string[] Labels)[] Topics =
    [
        ("Invoice INV-2600418 is 32 days overdue", "Hi Ingrid,\n\nOur records show invoice **INV-2600418** (NOK 48,250) is still open. Could you check whether the payment was sent?\n\n- Due: 7 Nov\n- Reminder sent: 21 Nov\n\nBest regards,\nMaja", ["customers", "urgent"]),
        ("Q4 budget review on Thursday", "Hello team,\n\nThe Q4 budget review is on **Thursday at 10:00** in the big meeting room. Please bring:\n\n1. Your department's forecast\n2. Open purchase orders\n3. Hiring plans for Q1\n\nThanks!", ["team", "finance"]),
        ("Freight rates for January", "Dear Ingrid,\n\nAttached are our updated freight rates from **1 January**. Diesel surcharges rise by 3.5%.\n\n| Route | Old | New |\n| --- | --- | --- |\n| Oslo - Hamburg | 14,200 | 14,700 |\n| Bergen - Rotterdam | 16,800 | 17,390 |\n\nKind regards,\nOla", ["finance"]),
        ("Audit: documents for year-end", "Hi,\n\nFor the year-end audit we need the bank reconciliations for November and the fixed-asset register. A shared folder is ready for you.\n\nSara", ["finance"]),
        ("New order: 40 pallets of coffee", "Hi Jonas,\n\nWe would like to order **40 pallets** of the Fjord Roast, delivery in week 51 if possible.\n\nThank you,\nLea", ["customers"]),
        ("Lunch on Friday?", "Anyone up for lunch at the new place by the harbour on Friday? :)", ["team"]),
        ("Credit note for damaged goods", "Hello,\n\nThree cartons arrived damaged (photos attached). Could you issue a credit note for NOK 6,420?\n\nErik", ["customers"]),
        ("Supplier contract renewal", "Ingrid,\n\nOur contract runs out on 31 December. We propose the same terms with a 2% volume discount above NOK 2M.\n\nNoah", []),
    ];

    private static MailThread[] Threads(int count)
    {
        var list = new MailThread[count];
        for (var i = 0; i < count; i++)
        {
            var topic = Topics[i % Topics.Length];
            var from = People[(i * 3 + 1) % People.Length];
            var at = Now.AddMinutes(-(i * 173 + 25 + (i % 5) * 31));
            var messages = new List<MailMessage>
            {
                new($"g{i}-1", from, [Me], i % 4 == 0 ? [People[0]] : [], at.AddHours(-(i % 3) * 5), topic.Body,
                    i % 3 == 0 ? [new MailAttachment(i % 2 == 0 ? "invoice.pdf" : "rates-2027.xlsx", 182_000 + i * 1_300, "application/pdf")] : []),
            };
            if (i % 3 == 1)
            {
                messages.Add(new($"g{i}-2", Me, [from], [], at.AddHours(-(i % 3) * 5 + 1), "Thanks, I will look into it today.", []));
                messages.Add(new($"g{i}-3", from, [Me], [], at, "Great, thank you!", []));
            }

            list[i] = new MailThread($"g{i}", count > Topics.Length && i >= Topics.Length ? topic.Subject + " (" + (i / Topics.Length + 1) + ")" : topic.Subject,
                messages, topic.Labels, Unread: i % 4 != 3 && i < 6, Starred: i % 5 == 1, Folder: i % 11 == 10 ? MailFolder.Archive : MailFolder.Inbox);
        }

        return list;
    }

    // Wide screens write in a dialog; phones in a sheet the height of the screen.
    private static bool Wide() => BrowserReadings.MatchMedia?.Invoke("(min-width: 768px)") ?? true;

    public static Node Build()
    {
        var model = new MailboxModel(Threads(24), Labels, Me) { Clock = () => Now };
        var dialogOpen = new Signal<bool>(false);
        var sheetOpen = new Signal<bool>(false);
        var draft = new Signal<MailDraft>(new MailDraft());
        var composeKey = new Signal<int>(0);
        var status = new Signal<string>("");

        void Compose(MailDraft d)
        {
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
        }

        void Close()
        {
            dialogOpen.Value = false;
            sheetOpen.Value = false;
        }

        // A new composer each time it opens, with the draft it was opened for.
        Node Composer() => Div(Style("display:contents"), Each(() => new[] { composeKey.Value }, k => k, _ => new BzMailComposer
        {
            Initial = draft.Peek(),
            Attributes = [Id("mail-composer")],
            OnSend = d =>
            {
                var sent = model.Send(d);
                status.Value = "Sent: " + sent.Subject;
                Close();
            },
            OnSaveDraft = d =>
            {
                model.SaveDraft(d);
                status.Value = "Draft saved";
                Close();
            },
            OnDiscard = Close,
        }.Render()));

        Content Title() => Text(() => draft.Value.ThreadId is null ? "New message" : draft.Value.Subject);

        return Div(Style("display:flex;flex-direction:column;gap:.75rem;width:100%;min-width:0"),
            Div(Style("display:flex;flex-wrap:wrap;align-items:center;gap:.5rem"),
                new BzButton { Attributes = [Id("mail-compose")], OnClick = () => Compose(new MailDraft()), ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = BzGlyphs.Pencil }, "Compose" }) },
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Attributes = [Id("mail-many")],
                    OnClick = () =>
                    {
                        model.Threads.Value = Threads(1000);
                        model.ShowFolder(MailFolder.Inbox);
                    },
                    ChildContent = new Slot(() => "Load 1,000 threads"),
                },
                P(Id("mail-status"), Attr("aria-live", "polite"), Style("margin:0;font-size:.875rem;color:var(--muted-foreground)"), Text(() => status.Value))),
            new BzMailbox
            {
                Model = model,
                Title = "Inbox",
                OnCompose = () => Compose(new MailDraft()),
                OnReply = (kind, thread) => Compose(MailDraft.ReplyTo(thread, kind, Me)),
                Attributes = [Id("mail-demo"), Style("height:min(42rem,calc(100dvh - 8rem))")],
            },
            new BzDialog
            {
                Open = dialogOpen,
                ChildContent = new Slot(() => new BzDialogContent
                {
                    Attributes = [Id("mail-dialog"), Style("max-width:44rem;width:calc(100% - 2rem)")],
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
                    Attributes = [Id("mail-sheet"), Style("height:100dvh;max-height:100dvh;overflow-y:auto;padding:0 1rem 1rem")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzSheetHeader { Attributes = [Style("padding-left:0;padding-right:3rem")], ChildContent = new Slot(() => new BzSheetTitle { ChildContent = new Slot(() => Title()) }) },
                        Composer(),
                    }),
                }),
            });
    }
}
