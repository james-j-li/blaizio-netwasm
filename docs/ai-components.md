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

They build on the ported conversation parts (`BzMessageScroller`, `BzMessage`, `BzBubble`,
`BzAttachment`), so a custom transcript can mix both. Live demos: the
[Chat](https://james-j-li.github.io/blaizio-netwasm/components/chat),
[Prompt Input](https://james-j-li.github.io/blaizio-netwasm/components/prompt-input) and
[Thinking](https://james-j-li.github.io/blaizio-netwasm/components/thinking) pages.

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
to the folded reasoning) and `Status` (replaces the activity line beside the dots). Throw to show
the exception's message on the reply with a Retry button. Stop cancels the token; what arrived stays.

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
  lambda so it updates while it streams.
- `ReplyActions` adds buttons under a finished reply, after Copy (feedback, Share).
- `Header`, `Empty` and `Toolbar` are slots for a title bar, the welcome screen and controls in the
  prompt box (a model picker, say).
- `UserVariant` and `AssistantVariant` pick the bubble looks (`Secondary` and the frameless `Ghost`
  by default).
- `session.Add(ChatRole.System, "...")` adds instructions the responder sees and the transcript hides.
- `session.Messages.Value = history` loads a saved conversation; `session.ReplyEnded` fires when a
  reply ends, to save it.

For a layout `BzChat` does not fit, build your own transcript from `ChatSession`, `BzMessageScroller`,
`BzMessage`, `BzBubble`, `BzStreamingText`, `BzThinking` and `BzPromptInput`: the Chat page's source
shows how they compose.

## Coding assistants: the MCP server

`BlaizioNw.Mcp` is an MCP server that gives Claude Code, Cursor, VS Code and other coding
assistants this library's component reference, demo source and guides, so the code they write uses
parameters that exist. It needs the .NET 10 SDK and runs offline:

```sh
claude mcp add blaizio -- dnx BlaizioNw.Mcp --prerelease --yes
```

Or in an `mcp.json` (VS Code: `.vscode/mcp.json`; Cursor: `.cursor/mcp.json`, with `mcpServers` in
place of `servers`):

```json
{
  "servers": {
    "blaizio": { "type": "stdio", "command": "dnx", "args": ["BlaizioNw.Mcp", "--prerelease", "--yes"] }
  }
}
```

Its tools: `get_overview`, `list_components`, `get_component` (by slug, label or type name, such as
`BzDataTable`), `search_docs` and `get_guide`. The same pages are resources at
`blaizio://components/{slug}` and `blaizio://guides/{topic}`. The content is the reference
`plugins/blaizio/scripts/gen-reference.mjs` generates, embedded at build time, so each release
serves its own docs.
