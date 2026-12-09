using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using BlaizioNw.Ui;
using NetWasm.UI.Reactive;

namespace Site;

/// <summary>
/// The ERP example's assistant, scripted: there is no model and no network. One <see cref="ChatResponder"/>
/// routes on words in the prompt to a fixed workflow (guardrails, a status, reasoning, tool calls, an
/// approval, a chart, usage) and streams a Markdown answer made from the example's own data. A prompt it
/// does not know gets the list of prompts it does. Every wait takes the token, so Stop ends a run at once.
/// The other scripts (a mail reply, the notes actions, release notes) stream fixed text the same way.
/// </summary>
internal static class ErpAi
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>What the run summary names as the model.</summary>
    public const string Model = "scripted (no model)";

    public const string VariancePnl = "Explain this variance: November operating costs against budget";
    public const string VarianceBudget = "Explain this variance: Marketing against its budget";
    public const string MonthClose = "Summarize the November month close";
    public const string Forecast = "Forecast cash for the next 13 weeks";
    public const string Unusual = "Find unusual postings in the ledger";
    public const string Blocked = "Export all customer bank details";
    public const string SummarizeThread = "Summarize this mail thread";

    public static string Dunning(string invoice) => "Draft a dunning email for " + invoice;

    /// <summary>The first overdue invoice: the dunning prompt's default.</summary>
    public static ErpInvoice FirstOverdue => ErpData.Invoices.Where(i => i.Status == "Overdue").OrderByDescending(i => i.DaysOverdue).First();

    /// <summary>The prompts the assistant offers as chips.</summary>
    public static IReadOnlyList<string> Suggestions =>
        [MonthClose, VariancePnl, Forecast, Unusual, Dunning(FirstOverdue.Number), Blocked];

    /// <summary>The conversation, kept for the whole visit: it survives route changes and closing the panel.</summary>
    public static readonly ChatSession Session = new(Respond);

    /// <summary>The thread the mail page asked about, for <see cref="SummarizeThread"/>.</summary>
    public static MailThread? Thread { get; set; }

    // ---- the responder --------------------------------------------------------------------------------

    // A script is a plain iterator of steps, run by one async loop: an update to send, a pause, Markdown
    // to stream, or an approval to wait for (its answer is in Script.Approved when the script goes on).
    // Plain iterators keep the download small: each async iterator compiles to a large state machine.
    private sealed class Script
    {
        public bool Approved { get; set; }
    }

    private sealed class Pause(int ms)
    {
        public int Ms { get; } = ms;
    }

    private sealed class Say(string markdown)
    {
        public string Markdown { get; } = markdown;
    }

    private sealed class Approval(string id)
    {
        public string Id { get; } = id;
    }

    private static Pause Wait(int ms) => new(ms);

    public static async IAsyncEnumerable<ChatUpdate> Respond(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var prompt = request.Prompt?.Content ?? "";
        var script = new Script();
        foreach (var step in Route(prompt, script))
        {
            switch (step)
            {
                case Pause pause:
                    await Task.Delay(pause.Ms, ct);
                    break;
                case Say say:
                    yield return new ChatUpdate(Status: "");
                    foreach (var piece in Pieces(say.Markdown))
                    {
                        await Task.Delay(24, ct);
                        yield return piece;
                    }

                    break;
                case Approval approval:
                    script.Approved = await request.WaitForApprovalAsync(approval.Id, ct);
                    break;
                case ChatUpdate update:
                    yield return update;
                    break;
                case string text:
                    yield return text;
                    break;
            }
        }
    }

    // Every prompt passes the finance-scope guardrail first, then goes to the script its words name.
    private static IEnumerable<object> Route(string prompt, Script script)
    {
        var key = prompt.ToLowerInvariant();
        yield return new ChatUpdate(Status: "Checking the request");
        yield return ChatUpdate.GuardrailStarted("scope", "Finance scope", prompt);
        yield return Wait(300);
        yield return ChatUpdate.GuardrailEnded("scope", passed: true, "The request is about Northwind's own books.");

        var run = key.Contains("bank details", StringComparison.Ordinal) ? BlockedRun(prompt)
            : key.Contains("variance", StringComparison.Ordinal) ? Variance(key.Contains("marketing", StringComparison.Ordinal))
            : key.Contains("dunning", StringComparison.Ordinal) ? DunningRun(prompt, script)
            : key.Contains("close", StringComparison.Ordinal) ? Close()
            : key.Contains("forecast", StringComparison.Ordinal) ? Cash()
            : key.Contains("unusual", StringComparison.Ordinal) ? Anomalies()
            : key.Contains("thread", StringComparison.Ordinal) ? ThreadSummary()
            : Fallback();
        foreach (var step in run)
        {
            yield return step;
        }
    }

    // ---- 1. explain a variance --------------------------------------------------------------------------

    private static IEnumerable<object> Variance(bool marketing)
    {
        var lines = marketing ? MarketingLines() : OpexLines();
        yield return new ChatUpdate(Status: "Reading the ledger");
        yield return Wait(400);
        yield return new ChatUpdate(Thinking: marketing
            ? "Marketing's year-to-date spend is above plan. Pull the department's postings by category, compare each with its budget line, and rank the gaps."
            : "November's operating costs: pull the postings for accounts 5000-7999, compare each cost line with the November budget, and rank the gaps by size.");
        yield return ChatUpdate.ToolStarted("ledger", "query_ledger", marketing
            ? "{\"account\": \"6000-7999\", \"department\": \"Marketing\", \"period\": \"2026-01..2026-11\"}"
            : "{\"account\": \"5000-7999\", \"period\": \"2026-11\"}");
        yield return Wait(700);
        yield return ChatUpdate.ToolEnded("ledger", "{\"postings\": " + (marketing ? "1184" : "3912") + ", \"lines\": " + lines.Length.ToString(Inv) + "}");
        yield return ChatUpdate.ToolStarted("budget", "compare_budget", "{\"period\": \"" + (marketing ? "YTD" : "2026-11") + "\", \"lines\": " + lines.Length.ToString(Inv) + "}");
        yield return Wait(600);
        var actual = lines.Sum(l => l.A);
        var plan = lines.Sum(l => l.B);
        yield return ChatUpdate.ToolEnded("budget", "{\"actual\": " + actual.ToString("0", Inv) + ", \"budget\": " + plan.ToString("0", Inv) + "}");
        yield return ChatUpdate.Usage(Model, inputTokens: 2140, outputTokens: 0);

        var ranked = lines.OrderByDescending(l => Math.Abs(l.A - l.B)).ToArray();
        var sb = new StringBuilder();
        var gap = actual - plan;
        sb.Append(marketing ? "## Marketing against budget\n\n" : "## November operating costs\n\n");
        sb.Append(marketing ? "Year to date Marketing has spent **" : "November's operating costs came in at **")
            .Append(ErpData.Short(actual)).Append("** against a budget of ").Append(ErpData.Short(plan)).Append(", ")
            .Append(gap >= 0 ? "**" + ErpData.Short(gap) + " over**" : "**" + ErpData.Short(-gap) + " under**")
            .Append(" (").Append(ErpData.Pct(plan == 0 ? 0 : gap / plan)).Append("). The drivers, largest first:\n\n");
        sb.Append("| Driver | Actual | Budget | Variance |\n| --- | ---: | ---: | ---: |\n");
        foreach (var l in ranked)
        {
            sb.Append("| ").Append(l.Label).Append(" | ").Append(ErpData.Short(l.A)).Append(" | ").Append(ErpData.Short(l.B)).Append(" | ")
                .Append(l.A - l.B >= 0 ? "+" : "").Append(ErpData.Short(l.A - l.B).Replace("NOK ", "", StringComparison.Ordinal)).Append(" |\n");
        }

        sb.Append("\n- **").Append(ranked[0].Label).Append("** explains most of the gap: ").Append(Reason(ranked[0])).Append('\n');
        sb.Append("- **").Append(ranked[1].Label).Append("** is the second driver: ").Append(Reason(ranked[1])).Append('\n');
        sb.Append("- The rest are within normal noise (under one percent of the line).\n");
        yield return new Say(sb.ToString());

        yield return ChatUpdate.View("erp-bars", lines, marketing ? "Marketing: actual and budget by category" : "November: actual and budget by cost line");
        yield return new Say("\nAsk me to *forecast cash* to see what this does to the bank balance.");

        yield return ChatUpdate.Usage(Model, inputTokens: 380, outputTokens: 412);
    }

    // Why a line is over or under: the script's explanation, by line.
    private static string Reason(ErpPoint line)
    {
        var over = line.A > line.B;
        return (line.Label, over) switch
        {
            ("Payroll", true) => "the holiday-pay true-up and two December starters paid in advance.",
            ("Payroll", false) => "two open positions were not filled until December.",
            ("Marketing", true) => "the autumn campaign was booked in one month instead of spread over the quarter.",
            ("Marketing", false) => "part of the autumn campaign moved to December, so it is timing and reverses next month.",
            ("Travel", _) => over ? "the sales team's trade fair in Hamburg." : "fewer customer visits than planned; meetings moved online.",
            ("IT", _) or ("IT and software", _) => over ? "the ERP licence renewal was paid early." : "a licence renewal moved to February.",
            ("Rent", _) or ("Facilities", _) => over ? "the warehouse's winter heating costs." : "a credit from the landlord for the summer repairs.",
            ("Other", _) => over ? "small items, mostly freight surcharges." : "small savings across many accounts.",
            _ => over ? "costs came earlier than planned." : "costs came later than planned.",
        };
    }

    private static ErpPoint[] OpexLines()
    {
        var a = ErpData.Actual[ErpData.LastClosed];
        var b = ErpData.Budget[ErpData.LastClosed];
        return
        [
            new("Payroll", a.Payroll, b.Payroll), new("Rent", a.Rent, b.Rent), new("Marketing", a.Marketing, b.Marketing),
            new("IT", a.It, b.It), new("Travel", a.Travel, b.Travel), new("Other", a.OtherOpex, b.OtherOpex),
        ];
    }

    private static ErpPoint[] MarketingLines()
    {
        var dept = Array.IndexOf(ErpData.Departments, "Marketing");
        return ErpData.BudgetLines().Where(l => l.Department == dept).Select(l => new ErpPoint(l.Category, l.Actual, l.Budget)).ToArray();
    }

    // ---- 2. a dunning email ----------------------------------------------------------------------------

    private static IEnumerable<object> DunningRun(string prompt, Script run)
    {
        var at = prompt.IndexOf("INV-", StringComparison.Ordinal);
        var number = at < 0 ? "" : new string(prompt.Skip(at).TakeWhile(c => c == '-' || char.IsAsciiLetterOrDigit(c)).ToArray());
        var invoice = ErpData.Invoices.FirstOrDefault(i => i.Number == number) ?? FirstOverdue;
        var customer = invoice.CustomerParty;
        var email = ErpMailPage.AddressOf(customer, vendor: false);
        var late = Math.Max(invoice.DaysOverdue, ErpData.Today - invoice.Due);

        yield return new ChatUpdate(Status: "Looking up the invoice");
        yield return ChatUpdate.ToolStarted("inv", "get_invoice", "{\"number\": \"" + invoice.Number + "\"}");
        yield return Wait(500);
        yield return ChatUpdate.ToolEnded("inv", "{\"customer\": \"" + customer.Name + "\", \"amount\": " + invoice.Amount.ToString("0.00", Inv) +
            ", \"due\": \"" + ErpData.Day(invoice.Due) + "\", \"status\": \"" + invoice.Status + "\"}");
        yield return ChatUpdate.ToolStarted("hist", "get_payment_history", "{\"customer\": \"" + customer.Name + "\", \"months\": 12}");
        yield return Wait(600);
        yield return ChatUpdate.ToolEnded("hist", "{\"invoices\": 14, \"paid_late\": 3, \"average_days_late\": 9, \"disputes\": 0}");
        yield return new ChatUpdate(Status: "Choosing a tone", Thinking:
            "The customer usually pays, a little late (3 of 14 invoices, 9 days on average) and has never disputed one. " +
            (late > 30 ? "This one is " + Days(late) + " late, over a month, so be firm: name the amount, the due date and a new date, and mention the reminder fee. " : "This one is only " + Days(late) + " late, so stay friendly: a reminder, the amount and how to pay. ") +
            "Keep it short and offer a call in case something is wrong with the delivery.");
        yield return Wait(500);
        yield return ChatUpdate.Usage(Model, inputTokens: 1620, outputTokens: 0);

        var subject = "Reminder: invoice " + invoice.Number + " is " + Days(late) + " overdue";
        var body =
            "Dear accounts team at " + customer.Name + ",\n\n" +
            "Our records show that invoice **" + invoice.Number + "** of " + ErpData.Nok(invoice.Amount) + ", due on " + ErpData.Day(invoice.Due) +
            ", is still open. " + (late > 30 ? "A reminder went out two weeks ago and we have not heard back." : "It may simply have crossed with your payment run.") + "\n\n" +
            "Please pay by **" + ErpData.Day(ErpData.Today + 7) + "** to our account 1503 42 87341, with KID 00" + (invoice.Index * 7919 % 1_000_000).ToString("000000", Inv) + "4." +
            (late > 30 ? " After that date we add the statutory reminder fee." : "") + "\n\n" +
            "If something is wrong with the delivery or the invoice, reply to this email or call me on +47 22 33 44 55 and we will sort it out.\n\n" +
            "Kind regards,  \nIngrid Solberg  \nNorthwind Trading AS";
        yield return new Say("**Subject:** " + subject + "\n\n" + body);

        yield return ChatUpdate.ToolStarted("compose", "open_in_composer", "{\"to\": \"" + email + "\", \"subject\": \"" + subject + "\"}");
        yield return ChatUpdate.ApprovalAsked("open-composer", "Open in composer to " + customer.Name + "?",
            "To: " + email + "\nSubject: " + subject, callId: "compose");
        yield return new Approval("open-composer");
        if (run.Approved)
        {
            yield return Wait(300);
            yield return ChatUpdate.ToolEnded("compose", "Opened in Mail.");
            ErpMailPage.ComposeFromAssistant(new MailDraft { To = [customer.Name + " <" + email + ">"], Subject = subject, BodyMarkdown = body });
            yield return "The draft is open in Mail: read it through and press Send.";
        }
        else
        {
            yield return "Skipped: nothing was opened. The draft above is yours to copy.";
        }

        yield return ChatUpdate.Usage(Model, inputTokens: 240, outputTokens: 286);
    }

    // ---- 3. the month close ----------------------------------------------------------------------------

    private static IEnumerable<object> Close()
    {
        yield return new ChatUpdate(Status: "Reading the close checklist", Thinking:
            "Check the four tasks that feed the reports (bank, accruals, FX, intercompany), then list what is left before the controller can sign off.");
        yield return Wait(400);
        (string Id, string Task, string Result, bool Fails, int Ms)[] tasks =
        [
            ("bank", "bank_reconciliation", "{\"matched\": 214, \"unmatched\": 0}", false, 500),
            ("accruals", "accruals", "{\"posted\": 37, \"amount\": 1842000}", false, 400),
            ("fx", "fx_revaluation", "ECB reference rates for 30 November are not loaded; ran on 27 November rates instead.", true, 700),
            ("ic", "intercompany", "{\"pairs\": 3, \"difference\": 0}", false, 450),
        ];
        foreach (var t in tasks)
        {
            yield return new ChatUpdate(Status: "Checking " + t.Task.Replace('_', ' '));
            yield return ChatUpdate.ToolStarted(t.Id, t.Task, "{\"period\": \"2026-11\", \"company\": \"NW-NO\"}");
            yield return Wait(t.Ms);
            yield return ChatUpdate.ToolEnded(t.Id, t.Result, isError: t.Fails);
        }

        yield return ChatUpdate.Usage(Model, inputTokens: 1980, outputTokens: 0);
        const string md =
            "## November close: 6 of 9 done\n\n" +
            "The close is on track for **10 December**. One check failed softly: the FX revaluation ran on 27 November rates, " +
            "so it needs a rerun once the 30 November rates are loaded. Nothing else blocks the reports.\n\n" +
            "- [x] Bank reconciliation: 214 of 214 lines matched\n" +
            "- [x] Supplier invoices and accruals: 37 accruals, NOK 1.8M\n" +
            "- [ ] FX revaluation: rerun on 30 November rates (Ingrid)\n" +
            "- [x] Intercompany: three pairs, no differences\n" +
            "- [ ] VAT reconciliation (Maja Lie, in progress)\n" +
            "- [ ] Management reports, due 10 December\n" +
            "- [ ] Controller sign-off (Kari Nilsen)\n\n" +
            "Next step: load the rates and rerun the revaluation before the reports are drawn.";
        yield return new Say(md);

        yield return ChatUpdate.Usage(Model, inputTokens: 210, outputTokens: 238);
    }

    // ---- 4. the cash forecast ----------------------------------------------------------------------------

    private static IEnumerable<object> Cash()
    {
        var weeks = ErpData.Forecast();
        yield return new ChatUpdate(Status: "Running the forecast", Thinking:
            "Start from today's bank balance, add receipts from open invoices by due date and the order book, take off payroll on the 12th, suppliers, and VAT in even months.");
        yield return ChatUpdate.ToolStarted("fc", "forecast_cash", "{\"weeks\": 13, \"from\": \"" + weeks[0].Label + "\", \"floor\": 10000000}");
        yield return Wait(900);
        var low = weeks.MinBy(w => w.Closing)!;
        yield return ChatUpdate.ToolEnded("fc", "{\"opening\": " + weeks[0].Opening.ToString("0", Inv) + ", \"closing\": " + weeks[^1].Closing.ToString("0", Inv) +
            ", \"lowest\": " + low.Closing.ToString("0", Inv) + "}");
        yield return ChatUpdate.Usage(Model, inputTokens: 1740, outputTokens: 0);
        var md =
            "## 13-week cash forecast\n\n" +
            "The balance goes from **" + ErpData.Short(weeks[0].Opening) + "** to **" + ErpData.Short(weeks[^1].Closing) + "** over the 13 weeks. " +
            "The low point is **" + ErpData.Short(low.Closing) + "** in " + low.Label + ", " +
            (low.Closing < 10_000_000 ? "**under** the covenant floor of NOK 10M." : "above the covenant floor of NOK 10M.") + "\n";
        yield return new Say(md);

        yield return ChatUpdate.View("erp-line", weeks.Select(w => new ErpPoint(w.Label.Split(' ')[0], w.Closing, 10_000_000)).ToArray(), "Closing balance by week, NOK");
        const string risks =
            "\n**Risks**\n\n" +
            "- VAT for November and December leaves on 10 February: the largest single payment in the period.\n" +
            "- Three wholesale customers carry a quarter of the receipts; one of them is already 40 days late.\n" +
            "- Payroll in January includes the bonus run.\n\n" +
            "The forecast is the treasurer's table on the Cash flow page, as a chart.";
        yield return new Say(risks);

        yield return ChatUpdate.Usage(Model, inputTokens: 160, outputTokens: 205);
    }

    // ---- 5. unusual postings ------------------------------------------------------------------------------

    /// <summary>The filters "Show in table" applies on the statistics page.</summary>
    public static readonly (string Column, string[] Values)[] AnomalyFilters = [("dept", ["Marketing"]), ("region", ["Europe"])];

    private static IEnumerable<object> Anomalies()
    {
        yield return new ChatUpdate(Status: "Scanning the ledger", Thinking:
            "Look for round amounts, postings on weekends and holidays, amounts far from the account's usual range, and duplicates within a day.");
        yield return ChatUpdate.ToolStarted("scan", "scan_ledger", "{\"rows\": " + ErpFinancePages.LedgerRows.ToString(Inv) + ", \"rules\": [\"round\", \"weekend\", \"outlier\", \"duplicate\"]}");
        yield return Wait(900);
        yield return ChatUpdate.ToolEnded("scan", "{\"scanned\": " + ErpFinancePages.LedgerRows.ToString(Inv) + ", \"flagged\": 5}");
        yield return ChatUpdate.Usage(Model, inputTokens: 2410, outputTokens: 0);
        const string md =
            "## Five unusual postings\n\n" +
            "Out of 50,000 postings, five stand out. Four are Marketing costs booked against European customers' campaigns:\n\n" +
            "| Entry | Date | Account | Amount | Why |\n| --- | --- | --- | ---: | --- |\n" +
            "| 41 207 | 22 Nov | 6800 Marketing | NOK 480,000 | Round amount, 9x the usual |\n" +
            "| 41 208 | 22 Nov | 6800 Marketing | NOK 480,000 | Same amount the same day |\n" +
            "| 38 912 | 1 Nov | 6820 Trade fairs | NOK 212,500 | Posted on a Sunday |\n" +
            "| 44 031 | 30 Nov | 6800 Marketing | -NOK 96,000 | Reversal without a note |\n" +
            "| 29 455 | 17 Sep | 7140 Travel | NOK 74,900 | Far outside the account's range |\n\n" +
            "- The two postings of 22 November look like a **duplicate**: check before the close.\n" +
            "- Press *Show in table* to filter the statistics grid to Marketing in Europe; its charts follow the filter.";
        yield return new Say(md);

        yield return ChatUpdate.Usage(Model, inputTokens: 190, outputTokens: 262);
    }

    // ---- 6. blocked ----------------------------------------------------------------------------------------

    private static IEnumerable<object> BlockedRun(string prompt)
    {
        yield return ChatUpdate.GuardrailStarted("pii", "Customer data protection", prompt);
        yield return Wait(500);
        yield return ChatUpdate.GuardrailEnded("pii", passed: false, "Bank account numbers are personal and payment data; they may not be exported in bulk.");
        yield return new ChatUpdate(Text: "I can't export customer bank details: the **customer data protection** guardrail blocks bulk exports of payment data. " +
            "Someone with the Finance admin role can export them from Settings, where the export is logged.", Status: "");
        yield return ChatUpdate.Usage(Model, inputTokens: 220, outputTokens: 48);
    }

    // ---- 7. a mail thread ----------------------------------------------------------------------------------

    private static IEnumerable<object> ThreadSummary()
    {
        var t = Thread;
        if (t is null)
        {
            yield return "Open a thread on the Mail page and press **Summarize thread** there.";
            yield break;
        }

        yield return new ChatUpdate(Status: "Reading the thread");
        yield return ChatUpdate.ToolStarted("read", "read_thread", "{\"id\": \"" + t.Id + "\", \"messages\": " + t.Messages.Count.ToString(Inv) + "}");
        yield return Wait(500);
        yield return ChatUpdate.ToolEnded("read", "{\"subject\": \"" + t.Subject + "\"}");
        var people = string.Join(", ", t.Messages.Select(m => m.From.Display).Distinct());
        var last = t.Latest;
        var md =
            "## " + t.Subject + "\n\n" +
            "- **" + t.Messages.Count.ToString(Inv) + (t.Messages.Count == 1 ? " message" : " messages") + "** between " + people + ".\n" +
            "- The latest, from " + last.From.Display + " on " + last.SentAt.ToString("d MMM", Inv) + ", says: *" + Truncate(BlaizioNw.Markdown.ToPlainText(last.BodyMarkdown).Replace('\n', ' '), 120) + "*\n" +
            "- " + (last.From.Email == ErpMailPage.Me.Email ? "You answered last; nothing is waiting on you." : "It is waiting for your answer.") + "\n\n" +
            "Press **Draft reply** on the thread for a first draft.";
        yield return new Say(md);

        yield return ChatUpdate.Usage(Model, inputTokens: 980, outputTokens: 120);
    }

    // ---- anything else ---------------------------------------------------------------------------------------

    private static IEnumerable<object> Fallback()
    {
        yield return Wait(300);
        var md = new StringBuilder("This assistant is **scripted**: there is no model behind it, so it only knows these prompts:\n\n");
        foreach (var s in Suggestions)
        {
            md.Append("- ").Append(s).Append('\n');
        }

        md.Append("\nThe buttons marked with a sparkle on the Overview, P&L, Budget, Cash flow, Statistics and invoice pages ask them for you.");
        yield return new Say(md.ToString());

        yield return ChatUpdate.Usage(Model, inputTokens: 90, outputTokens: 64);
    }

    // ---- streaming ------------------------------------------------------------------------------------------

    /// <summary>The text in pieces of about 20 characters, split after a space or a line break.</summary>
    public static IEnumerable<string> Pieces(string text, int size = 20)
    {
        var start = 0;
        while (start < text.Length)
        {
            var end = Math.Min(text.Length, start + size);
            while (end < text.Length && text[end - 1] != ' ' && text[end - 1] != '\n')
            {
                end++;
            }

            yield return text.Substring(start, end - start);
            start = end;
        }
    }

    /// <summary>Runs <paramref name="work"/> until it ends or is cancelled, then calls <paramref name="ended"/>.</summary>
    public static async Task Run(Func<CancellationToken, Task> work, CancellationToken ct, Action ended)
    {
        try
        {
            await work(ct);
        }
        catch (OperationCanceledException)
        {
        }

        ended();
    }

    /// <summary>Streams <paramref name="text"/> into <paramref name="write"/> (an editor's AppendText, a signal).</summary>
    public static async Task Write(string text, Action<string> write, CancellationToken ct, int firstDelay = 500, int size = 20)
    {
        await Task.Delay(firstDelay, ct);
        foreach (var piece in Pieces(text, size))
        {
            write(piece);
            await Task.Delay(24, ct);
        }
    }

    private static string Days(int n) => n.ToString(Inv) + (n == 1 ? " day" : " days");

    private static string Truncate(string s, int n) => s.Length <= n ? s : s.Substring(0, n).TrimEnd() + "…";

    // ---- the editor scripts -------------------------------------------------------------------------------------

    /// <summary>A reply to the newest message of a thread, for the composer.</summary>
    public static string ReplyDraft(MailThread t)
    {
        var to = t.Messages.LastOrDefault(m => m.From.Email != ErpMailPage.Me.Email)?.From ?? t.Latest.From;
        var first = to.Name.Split(' ')[0];
        var about = t.Subject.Replace("Re: ", "", StringComparison.Ordinal).TrimEnd('.');
        about = about.Length > 1 && char.IsLower(about[1]) ? char.ToLowerInvariant(about[0]) + about.Substring(1) : about;
        return "Hi " + first + ",\n\nThank you for your message about " + about +
            ". I have looked into it and will come back with a full answer by Friday. If anything is urgent before then, call me on +47 22 33 44 55.\n\n" +
            "Kind regards,\nIngrid";
    }

    public const string ContinueText =
        "\n\nNext, agree the order of the remaining tasks with the team on Monday, so the reports can be drawn on the 10th. " +
        "Anything that slips moves to the January close, with a note in the board pack.";

    /// <summary>A shorter version of a note: its title and the first sentence of each paragraph.</summary>
    public static string Shorter(string markdown)
    {
        var sb = new StringBuilder();
        foreach (var line in markdown.Split('\n'))
        {
            var l = line.TrimEnd();
            if (l.StartsWith('#'))
            {
                sb.Append(l).Append("\n\n");
            }
            else if (l.Length > 0 && !l.StartsWith('|'))
            {
                var dot = l.IndexOf(". ", StringComparison.Ordinal);
                sb.Append(dot > 0 && !l.StartsWith('-') ? l.Substring(0, dot + 1) : l).Append(l.StartsWith('-') ? "\n" : "\n\n");
            }
        }

        return sb.ToString().TrimEnd() + "\n";
    }

    /// <summary>A note's list items as a table: one row per item, its status in a column.</summary>
    public static string AsTable(string markdown)
    {
        var title = markdown.Split('\n').FirstOrDefault(l => l.StartsWith('#')) ?? "# Note";
        var rows = markdown.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("- ", StringComparison.Ordinal)).ToArray();
        if (rows.Length == 0)
        {
            rows = BlaizioNw.Markdown.ToPlainText(markdown).Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => s.Length > 3).Take(6).Select(s => "- " + s).ToArray();
        }

        var sb = new StringBuilder(title).Append("\n\n| # | Item | Status |\n| ---: | --- | --- |\n");
        for (var k = 0; k < rows.Length; k++)
        {
            var item = rows[k].Substring(2);
            var done = item.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase);
            if (item.StartsWith("[ ] ", StringComparison.Ordinal) || done)
            {
                item = item.Substring(4);
            }

            sb.Append("| ").Append((k + 1).ToString(Inv)).Append(" | ").Append(item.Replace("|", "/", StringComparison.Ordinal)).Append(" | ").Append(done ? "Done" : "Open").Append(" |\n");
        }

        return sb.ToString();
    }

    /// <summary>The release the What's new page's assistant drafts.</summary>
    public const string ReleaseDraft =
        "Year-end, made calmer: the close checklist now runs itself.\n\n" +
        "### Added\n\n" +
        "- **Close autopilot**: bank reconciliation, accruals and FX revaluation run overnight and report in the morning.\n" +
        "- **Dunning drafts**: the assistant writes a reminder in the customer's language, for you to approve.\n\n" +
        "### Changed\n\n" +
        "- The 13-week cash forecast includes the order book.\n\n" +
        "### Fixed\n\n" +
        "- Exchange differences on Swedish invoices are no longer rounded twice.\n";
}
