using System.Runtime.CompilerServices;
using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ChatSection
{
    public const string Title = "Chat";

    // A stand-in for a model: it streams a canned answer word by word. In an app this function calls
    // your own server (which holds the model key) and yields what the model streams back.
    internal static async IAsyncEnumerable<ChatUpdate> DemoResponder(ChatRequest request, [EnumeratorCancellation] CancellationToken ct)
    {
        var prompt = request.Prompt?.Content ?? "";
        yield return new ChatUpdate(Status: "Reading the component docs");
        await Task.Delay(500, ct);
        yield return new ChatUpdate(Thinking: "The question is about " + (prompt.Length > 40 ? prompt[..40] + "…" : prompt) + ". ");
        await Task.Delay(300, ct);
        yield return new ChatUpdate(Thinking: "A short answer with an example will do.", Status: "Writing");
        await Task.Delay(300, ct);
        if (prompt.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The model is not reachable right now (a demo error). Press Retry.");
        }

        var files = request.Prompt?.Attachments ?? [];
        var answer = (files.Count > 0 ? "I can see " + string.Join(", ", files.Select(f => f.Name)) + ". " : "") +
            "BzChat renders a ChatSession, and the session asks your `ChatResponder` for each reply. " +
            "The responder is a plain C# async iterator:\n\n- call **your own server**, which holds the model key;\n- yield the text as it streams in.\n\n" +
            "Replies here render as Markdown through `ReplyContent`. Press Stop to cut a reply short, or ask me to fail to see an error with Retry.";
        foreach (var word in answer.Split(' '))
        {
            await Task.Delay(35, ct);
            yield return word + " ";
        }
    }

    public static Node Build()
    {
        var session = new ChatSession(DemoResponder);
        return Div(Style("display:flex;flex-direction:column;width:40rem;max-width:100%;height:32rem;border:1px solid var(--border);border-radius:.75rem;overflow:hidden"),
            Attr("id", "chat-demo"),
            new BzChat
            {
                Session = session,
                Suggestions = ["How do I wire BzChat to my model?", "Show me an error"],
                Accept = "image/*,.pdf,.txt,.md",
                // Replies as Markdown; the caret shows while this text is still being written.
                ReplyContent = new Slot<ChatMessage>(m => new BzMarkdown
                {
                    Text = new Prop<string>(() => m.Text.Value),
                    Streaming = new Prop<bool>(() => m.TextStreaming),
                }),
                MaxFileSize = 5_000_000,
                Header = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = BzGlyphs.Sparkles, Attributes = [Class("size-4 text-muted-foreground")] },
                    Span(Class("text-sm font-medium"), "Assistant"),
                    Div(Class("ms-auto")),
                    new BzButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ButtonSize.Sm,
                        Attributes = [Id("chat-new")],
                        OnClick = session.Clear,
                        ChildContent = new Slot(() => "New chat"),
                    },
                }),
            });
    }
}
