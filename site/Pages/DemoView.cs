using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// One demo: the live component under Preview, its C# source under Code. The source is the gallery
/// section file itself, fetched the first time Code is opened, so what you read is what runs.
/// </summary>
public sealed class DemoView(Demo demo, int index) : Component
{
    protected override Node Build()
    {
        var code = new Signal<string?>(null);
        var requested = false;

        void Load()
        {
            if (requested)
            {
                return;
            }

            requested = true;
            _ = Fetch();
        }

        async Task Fetch()
        {
            try
            {
                code.Value = await SiteJs.FetchText(demo.SourceFile);
            }
            catch (Exception e)
            {
                code.Value = "// Could not load the source: " + e.Message;
            }
        }

        var prefix = "demo-" + index;
        return new BzTabs
        {
            DefaultValue = "preview",
            OnValueChange = v => { if (v == "code") Load(); },
            Attributes = [Id(prefix), Class("flex flex-col gap-3")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzTabsList
                {
                    Variant = TabsListVariant.Line,
                    AriaLabel = "Demo",
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzTabsTrigger { Value = "preview", ChildContent = new Slot(() => "Preview") },
                        new BzTabsTrigger { Value = "code", ChildContent = new Slot(() => "Code") },
                    }),
                },
                new BzTabsContent
                {
                    Value = "preview",
                    ChildContent = new Slot(() => Div(
                        Class("demo-stage rounded-xl border border-border bg-background p-6 sm:p-10"),
                        demo.Build())),
                },
                new BzTabsContent
                {
                    Value = "code",
                    ChildContent = new Slot(() => new BzCodeBlock
                    {
                        Attributes = [Class("max-h-[36rem] overflow-auto")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzCodeBlockHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzCodeBlockTitle { ChildContent = new Slot(() => FileName(demo.SourceFile)) },
                                    new BzCodeBlockActions { ChildContent = new Slot(() => new BzCodeBlockCopyButton()) },
                                }),
                            },
                            new BzCodeBlockContent { Code = code, Language = "csharp", LineNumbers = true },
                        }),
                    }),
                },
            }),
        }.Render();
    }

    private static string FileName(string path)
    {
        var name = path.Substring(path.LastIndexOf('/') + 1);
        return name.EndsWith(".txt", StringComparison.Ordinal) ? name.Substring(0, name.Length - 4) : name;
    }
}
