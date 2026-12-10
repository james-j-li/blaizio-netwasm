# AI components

Building blocks for apps that talk to a language model: a complete chat panel, and the parts it is
made of. They hold no model SDK, key or endpoint. You give them a function that streams the reply,
and wire that function to any model.

| Component | What it is |
| --- | --- |
| `BzChat` | A chat panel: transcript, welcome screen with suggested prompts, prompt box. Renders a `ChatSession`. |
| `ChatSession` | The conversation and its streaming reply: Send, Stop, Retry, Clear. Usable without `BzChat`. |
| `BzPromptInput` | A prompt box that grows with its text: attachments, your own toolbar controls, Send that turns into Stop. Enter sends, Shift+Enter starts a new line. |
| `BzThinking` | Pulsing dots and a label ("Thinking", "Searching the docs") in a polite status region. |
| `BzReasoning` | The model's visible reasoning, folded under a trigger. |
| `BzStreamingText` | Text that arrives a piece at a time, with a caret and `aria-busy` until it ends. |
| `BzMarkdown` | A reply rendered as Markdown (headings, lists, tables, highlighted code), safely, while it streams. See [markdown-and-editor.md](markdown-and-editor.md). |
| `BzToolCall` | A tool call as one compact row (name, status, duration) that opens to its arguments and result. Running, done, failed, stopped, skipped, or awaiting approval. |
| `BzApproval` | A question before the model acts, with Approve and Reject; then a quiet line with the outcome. |
| `BzChatView` | The card a rich result (a chart, a table) is drawn in, with an Expand button that opens a sheet. |
| `BzRunSummary` | A quiet one-line summary of a finished reply: "Stopped", tokens, duration, tool calls, guardrails, cost. |

They build on the ported conversation parts (`BzMessageScroller`, `BzMessage`, `BzBubble`,
`BzAttachment`), so a custom transcript can mix both. Live demos: the
[Chat](https://james-j-li.github.io/blaizio-netwasm/components/chat),
[Prompt Input](https://james-j-li.github.io/blaizio-netwasm/components/prompt-input) and
[Thinking](https://james-j-li.github.io/blaizio-netwasm/components/thinking) and
[Tool Call](https://james-j-li.github.io/blaizio-netwasm/components/tool-call) pages; the Chat page's
"Agent run" demo shows tools, a view, an approval and usage together.

## A chat in ten lines

```csharp
using System.Runtime.CompilerServices;
using BlaizioNw.Ui;

var session = new ChatSession(Reply);

new BzChat
{
    Session = session,
    Suggestions = ["Summarise this week", "What is overdue?"],
    Attributes = [Class("h-[32rem]")],
};

// Streams the reply to the conversation. Yield text as it arrives.
async IAsyncEnumerable<ChatUpdate> Reply(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
{
    yield return new ChatUpdate(Status: "Looking it up");   // shown beside the thinking dots
    await foreach (var piece in MyBackend.StreamAsync(request, ct))
        yield return piece;                                  // a string converts to text
}
```

A `ChatUpdate` carries any of three things: `Text` (appended to the answer), `Thinking` (appended
to the folded reasoning) and `Status` (replaces the activity line beside the dots); its factories
add tool calls, approvals, views and usage (see [Agents](#agents-tools-approvals-views-and-usage)). Throw to show
the exception's message on the reply with a Retry button. Stop cancels the token; what arrived stays
(see [How a run ends](#how-a-run-ends-stopped-rejected-skipped-blocked)).

## Wiring a model

**Never put a model key in browser code.** Everything in a NetWasm app is downloaded to the browser,
so call your own server, which holds the key and calls the model.

In the browser, read your server's streamed response and yield each piece. A sketch with
`HttpClient`, for a server that writes the reply as plain text as it arrives:

```csharp
async IAsyncEnumerable<ChatUpdate> Reply(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
{
    var body = JsonContent.Create(request.Messages.Select(m => new { role = m.Role.ToString().ToLowerInvariant(), content = m.Content }));
    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/chat") { Content = body };
    using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct);
    response.EnsureSuccessStatusCode();
    using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
    var buffer = new char[256];
    int read;
    while ((read = await reader.ReadAsync(buffer, ct)) > 0)
        yield return new string(buffer, 0, read);
}
```

On the server, any SDK works. With `Microsoft.Extensions.AI`, one `IChatClient` covers OpenAI,
Azure, Anthropic, Ollama and others:

```csharp
app.MapPost("/api/chat", async (ChatTurn[] turns, IChatClient model, HttpResponse response, CancellationToken ct) =>
{
    response.ContentType = "text/plain; charset=utf-8";
    var messages = turns.Select(t => new ChatMessage(new ChatRole(t.Role), t.Content));
    await foreach (var update in model.GetStreamingResponseAsync(messages, cancellationToken: ct))
    {
        await response.WriteAsync(update.Text, ct);
        await response.Body.FlushAsync(ct);
    }
});
```

Attachments reach the responder as `ChatAttachment` (name, size, type), with the picked file in
`File`: `await attachment.File!.ReadAllBytesAsync(maxAllowedSize)` reads it to upload. History loaded
from elsewhere has no `File`.

## Customizing

- `ReplyContent` renders a reply's text your way (Markdown, citations). Read `m.Text.Value` inside a
  lambda so it updates while it streams. In a reply with tool calls, approvals or views it is called
  once per text part, with a message whose `Text` is that part's text; `m.TextStreaming` is true only
  while that part is still being written. Replies are plain text by default; for Markdown:

  ```csharp
  ReplyContent = new Slot<ChatMessage>(m => new BzMarkdown
  {
      Text = new Prop<string>(() => m.Text.Value),
      Streaming = new Prop<bool>(() => m.TextStreaming),
  }),
  ```

  `BzMarkdown` never renders HTML from the model, and links to anything but `http`, `https`,
  `mailto`, `tel` or a relative URL show as text ([markdown-and-editor.md](markdown-and-editor.md)).
- `ReplyActions` adds buttons under a finished reply, after Copy (feedback, Share).
- `Header`, `Empty` and `Toolbar` are slots for a title bar, the welcome screen and controls in the
  prompt box (a model picker, say). `AbovePrompt` is a band between the transcript and the prompt box,
  in the prompt's column (a notice, the files in context, quick actions).
- `SuggestionsMode = ChatSuggestionsMode.Keep` keeps the `Suggestions` after the first message, as one
  row of chips above the prompt box that scrolls sideways; they are disabled while a reply is written
  and 44px tall on touch screens. The default, `Welcome`, shows them on the welcome screen only.
- `UserVariant` and `AssistantVariant` pick the bubble looks (`Secondary` and the frameless `Ghost`
  by default).
- `session.Add(ChatRole.System, "...")` adds instructions the responder sees and the transcript hides.
- `session.Messages.Value = history` loads a saved conversation; `session.ReplyEnded` fires when a
  reply ends, to save it.

For a layout `BzChat` does not fit, build your own transcript from `ChatSession`, `BzMessageScroller`,
`BzMessage`, `BzBubble`, `BzStreamingText`, `BzThinking` and `BzPromptInput`: the Chat page's source
shows how they compose.

## Agents: tools, approvals, views and usage

A reply is an ordered list of **parts** (`ChatMessage.Parts`): text, reasoning, tool calls, approvals
and views, in the order they arrived. A responder that yields only text gets one text part and
looks exactly as before; `ChatMessage.Text` and `Thinking` still hold all the text and reasoning,
joined. Text that arrives after a tool call (or any other part) starts a new text bubble below it.

The `ChatUpdate` factories report the rest. Tool inputs and outputs are plain strings: format them
(as JSON, say) yourself.

```csharp
async IAsyncEnumerable<ChatUpdate> Agent(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
{
    yield return new ChatUpdate(Status: "Querying metrics");
    yield return ChatUpdate.ToolStarted("call-1", "query_metrics", "{\"range\": \"last_7_days\"}");
    var result = await MyServer.RunToolAsync("query_metrics", ct);
    yield return ChatUpdate.ToolEnded("call-1", result);            // isError: true for a failure
    yield return ChatUpdate.Usage("my-model", inputTokens: 1240, outputTokens: 86);

    yield return "Sign-ups rose 18% last week.";
    yield return ChatUpdate.View("signups", days, "Sign-ups by day");

    yield return ChatUpdate.ToolStarted("call-2", "send_email", "{\"to\": \"team@example.com\"}");
    yield return ChatUpdate.ApprovalAsked("send", "Email this summary to the team?", "To: team@example.com",
        callId: "call-2");                                           // the call it gates
    if (await request.WaitForApprovalAsync("send", ct))             // true for Approve, false for Reject
        yield return ChatUpdate.ToolEnded("call-2", await MyServer.SendAsync(ct));
    // On Reject, do not run the tool and send nothing for it: the session ends call-2 as Skipped.
}
```

- **Tool calls** (`ToolStarted`, `ToolArgs` for arguments that stream, `ToolEnded`) draw a
  `BzToolCall`: the name shimmers while it runs, a failure turns destructive, and the row opens to
  the arguments and the result.
- **Approvals** (`ApprovalAsked`) draw a `BzApproval`. The responder waits with
  `request.WaitForApprovalAsync(id, ct)`; the buttons call `session.Approve(id)` or
  `session.Reject(id)`, which you can also call yourself. Stop cancels a waiting approval (the wait
  throws `OperationCanceledException`) and ends running tool calls as Cancelled ("Stopped").
- **A tool that waits for approval**: start it, then ask with `ApprovalAsked(id, title, detail, callId)`.
  While the approval waits, `BzChat` shows the call as "Awaiting approval" (no shimmer). If the person
  rejects, do not run the tool and send no `ToolEnded` for it: the session ends the call as
  `ToolCallStatus.Skipped` ("Skipped", "Not run"), so it never shows as done. A tool you decide not to
  run for another reason ends with `ChatUpdate.ToolSkipped(callId, reason)`. Without a `callId`, ask
  first and start the tool only when approved, as before.
- **Views** (`View(kind, spec, title)`) draw the renderer registered for `kind`, in a
  `BzChatView` card 20rem high with an Expand button that opens it in a sheet. Register renderers on
  `ChatViews.Default` or on your own `ChatViews` given to `BzChat.Views`. BlaizioNw.Ui has no chart or
  grid dependency: register whichever component you use. An unknown kind or a spec of another type
  shows a small "This view is not available here" card, never an exception.

```csharp
var views = new ChatViews()
    .Register<SignupDay[]>("signups", days => new BzChart<SignupDay> { Data = days, /* ... */ }.Render());
new BzChat { Session = session, Views = views };
```

### The run record and usage

Every reply gets a `ChatRun` (`ChatMessage.Run`): `Model`, `InputTokens`, `OutputTokens`,
`CachedInputTokens`, `StartedAt`, `FirstTextAt`, `EndedAt`, `Duration`, `TimeToFirstText`, `Error` and
`Steps`. The session stamps the times and records a `Tool` step for every tool call and an `Approval`
step for every approval. `ChatUpdate.Usage` supplies the model and tokens (several add up; the latest
model wins; cached input tokens are counted apart from `InputTokens`). Report steps of your own, nested
through `parentId`, with `ChatUpdate.StepStarted(id, ChatRunStepKind.Model, "planner")` and
`ChatUpdate.StepEnded(id, output, isError, inputTokens, outputTokens)`; tool calls take a `parentId` too.
`session.RunEnded += (reply, run) => ...` hands the finished run over, to log or bill.

**Guardrails** are steps too: `ChatUpdate.GuardrailStarted(id, name, input, parentId)` starts a
`ChatRunStepKind.Guardrail` step, and `ChatUpdate.GuardrailEnded(id, passed, output)` ends it as `Done`
when it passed or `Blocked` when it said no, with `output` saying why. A guardrail that crashed is not
blocked: end it with `StepEnded(id, message, isError: true)`, which records `Error`. The run summary
shows the guardrails with a shield: "passed", or "blocked" when one blocked.

```csharp
yield return ChatUpdate.GuardrailStarted("pii", "PII filter", input: prompt);
if (await MyServer.ContainsPersonalDataAsync(prompt, ct))
{
    yield return ChatUpdate.GuardrailEnded("pii", passed: false, "The prompt contains a card number.");
    yield return "I can't work with card numbers here.";
    yield break;
}
yield return ChatUpdate.GuardrailEnded("pii", passed: true);
```

### How a run ends: stopped, rejected, skipped, blocked

The session records every ending explicitly, so a reader of `ChatRun` (a log, a billing job, a
flow debugger) never has to guess:

| What happened | `ChatRun.Outcome` | Tool call part | Run step |
| --- | --- | --- | --- |
| The responder finished | `Done` | `Done` (a call still running ends Done) | `Done` |
| The responder threw | `Error`, with `Error` | `Error` | `Error` |
| The person pressed Stop | `Stopped` (`run.Stopped`) | `Cancelled`, ended at the stop | `Cancelled`, ended at the stop |
| An approval was rejected | | the call it names: `Skipped` | approval `Rejected` (output "Rejected"); the call `Skipped` |
| An approval was never answered | | the call it names: `Skipped` (`Cancelled` on Stop) | approval `Cancelled` (output "Cancelled") |
| `ToolSkipped(callId, reason)` | | `Skipped`, result `reason` | `Skipped`, output `reason` |
| A guardrail said no | | | `Blocked`, output why |

`ChatRunStepStatus` values after `Error` (`Cancelled`, `Rejected`, `Skipped`, `Blocked`) and
`ToolCallStatus` values after `Error` (`Cancelled`, `Skipped`) are new in this version; a `switch` over
them should keep a default branch.

Prices are yours; nothing is built in:

```csharp
var pricing = new ChatPricing().Add("my-model", inputPerMillion: 3m, outputPerMillion: 15m, cachedInputPerMillion: 0.3m);
decimal? cost = pricing.Cost(run);                                   // null for an unknown model

new BzChat
{
    Session = session,
    UsageDetail = ChatUsageDetail.Summary,   // None (default), Summary or Full
    Pricing = pricing,                       // the cost shows only with a table that knows the model
};
```

`Summary` adds a quiet line under each finished reply ("1.8k in · 320 out · 4.2 s · 2 tools ·
$0.0076"). `Full` also names the model and makes the line a button that calls
`BzChat.OnRunOpen(reply)`, to open a run inspector of your own.

## The scheduler's assistant: tools over a schedule

The scheduler chrome's **Ask the schedule** panel (`BlaizioNw.Scheduler.Assistant`, `chrome.UseAssistant()`)
is a worked example of these parts on a real tool set: its transcript is made of `BzMessage`, `BzBubble`,
`BzToolCall`, `BzReasoning` and `BzApproval`, and every tool answer is a `ChatUpdate.View` drawn as a card.
With no responder it answers by rule, with no model. To plug in your own, give
`SchedulerAssistantOptions.Responder` a `ChatResponder` that hands `assistant.Tools.DescribeJson()` to your
model and runs each tool call through `assistant.Tools.Call(name, json, callId)` (it yields the tool
call, the card and, for a change, an approval that waits for the person: `RequireHumanAccept` is on).
The library makes no network call; the snippet on
[`/scheduler/assistant`](https://james-j-li.github.io/blaizio-netwasm/scheduler/assistant) posts to your
own endpoint with a plain `HttpClient`. See
[the website and the scheduler](website-and-scheduler.md#scheduler-chrome).

## Pawtrace: the agent flow, views in chat and AI usage

[Pawtrace](https://github.com/james-j-li/Pawtrace) is the family's UI kit for agent-powered apps,
built on these components: it reads `ChatSession`'s reply parts and run record and follows the theme.
It adds an agent flow view with live state and replay (`PtAgentFlow`), a run inspector
(`PtRunInspector`), the debugger that holds both and a workspace that puts it beside `BzChat`
(`PtAgentDebugger`, `PtAgentWorkspace`), views in chat replies: charts over millions of rows,
tables, figures and timelines (`Pawtrace.Views`, on BzPlot and BzDataGrid), and an AI usage dashboard
over every run a chat session records (`PtRunRecorder`, `IChatRunStore`, `PtAiUsage`). It is a
separate kit, an early preview not yet on NuGet. Its scripted demos run on
[Pawtrace's own site](https://james-j-li.github.io/Pawtrace/); this site's AI category links to them
(each opens in a new tab):

- [Agent Flow](https://james-j-li.github.io/Pawtrace/flow): a support agent with guardrails, tools, a
  sub-agent and an approval, beside its live flow, waterfall and replay;
- [Ask Your Data](https://james-j-li.github.io/Pawtrace/data): an analyst whose replies are views,
  among them a chart over 1,000,000 rows made in the browser;
- [AI Usage](https://james-j-li.github.io/Pawtrace/usage): tokens, cost, errors and latency by model
  over 100,000 runs made in the browser, every run one press from its waterfall.

How the site lists them: [docs/website-and-scheduler.md](website-and-scheduler.md#pawtrace).

## Coding assistants: the MCP server

`BlaizioNw.Mcp` is an MCP server that gives Claude Code, Cursor, VS Code and other coding
assistants this library's component reference, demo source and guides, so the code they write uses
parameters that exist. It needs the .NET 10 SDK and runs offline:

```sh
claude mcp add blaizio -- dnx BlaizioNw.Mcp --yes
```

Or in an `mcp.json` (VS Code: `.vscode/mcp.json`; Cursor: `.cursor/mcp.json`, with `mcpServers` in
place of `servers`):

```json
{
  "servers": {
    "blaizio": { "type": "stdio", "command": "dnx", "args": ["BlaizioNw.Mcp", "--yes"] }
  }
}
```

Its tools: `get_overview`, `list_components`, `get_component` (by slug, label or type name, such as
`BzDataTable`), `search_docs` and `get_guide`. The same pages are resources at
`blaizio://components/{slug}` and `blaizio://guides/{topic}`. The content is the reference
`plugins/blaizio/scripts/gen-reference.mjs` generates, embedded at build time, so each release
serves its own docs.
