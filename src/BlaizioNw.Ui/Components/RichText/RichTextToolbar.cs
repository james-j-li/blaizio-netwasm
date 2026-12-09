// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The editor's toolbar: one scrolling row (phones swipe it), pressed states from
/// <see cref="RichTextState"/>, a block-type select and a link popover. A press on a button never
/// takes focus from the text (the script cancels it), so the phone's keyboard stays up.
/// </summary>
internal static class RichTextToolbar
{
    // 44px targets on touch screens.
    private const string ToolClasses = "pointer-coarse:size-11 pointer-coarse:min-w-11";

    public static Node Build(
        RichTextTools tools,
        Slot? extra,
        RichTextState state,
        Prop<bool> readOnly,
        Action<string, string?> exec,
        Signal<bool> linkOpen,
        Signal<string> linkUrl,
        Action<string?> requestLink)
    {
        var items = new List<Content>();
        var group = new List<Content>();

        void Flush()
        {
            if (group.Count == 0)
            {
                return;
            }

            if (items.Count > 0)
            {
                items.Add(new BzToolbarSeparator { Attributes = [Class("mx-0.5 h-5")] });
            }

            items.AddRange(group);
            group.Clear();
        }

        Content Tool(string label, Icon icon, string command, Func<bool>? pressed = null, string? keys = null, Func<bool>? disabled = null) =>
            new BzToolbarButton
            {
                Size = ToggleSize.Sm,
                Disabled = new Prop<bool>(() => readOnly.Value || (disabled?.Invoke() ?? false)),
                FocusableWhenDisabled = true,
                OnClick = () => exec(command, null),
                Attributes =
                [
                    Attr("data-command", command),
                    Attr("aria-label", label),
                    Attr("title", label),
                    keys is null ? Spread() : Attr("aria-keyshortcuts", keys),
                    pressed is null ? Spread() : Attr("aria-pressed", () => pressed() ? "true" : "false"),
                    Class(ToolClasses),
                ],
                ChildContent = new Slot(() => new BzIcon { Icon = icon }),
            };

        bool Has(RichTextTools tool) => (tools & tool) != 0;

        if (Has(RichTextTools.History))
        {
            group.Add(Tool("Undo", BzGlyphs.Undo, "undo", keys: "Control+Z Meta+Z", disabled: () => !state.CanUndo.Value));
            group.Add(Tool("Redo", BzGlyphs.Redo, "redo", keys: "Control+Shift+Z Meta+Shift+Z", disabled: () => !state.CanRedo.Value));
            Flush();
        }

        if (Has(RichTextTools.Headings))
        {
            group.Add(BlockSelect(state, readOnly, exec));
            Flush();
        }

        if (Has(RichTextTools.Bold))
        {
            group.Add(Tool("Bold", BzGlyphs.Bold, "bold", () => state.Bold.Value, "Control+B Meta+B"));
        }

        if (Has(RichTextTools.Italic))
        {
            group.Add(Tool("Italic", BzGlyphs.Italic, "italic", () => state.Italic.Value, "Control+I Meta+I"));
        }

        if (Has(RichTextTools.Strike))
        {
            group.Add(Tool("Strikethrough", BzGlyphs.Strikethrough, "strike", () => state.Strike.Value, "Control+Shift+X Meta+Shift+X"));
        }

        if (Has(RichTextTools.Code))
        {
            group.Add(Tool("Inline code", BzGlyphs.Code, "code", () => state.Code.Value, "Control+E Meta+E"));
        }

        if (Has(RichTextTools.Link))
        {
            group.Add(LinkTool(state, readOnly, exec, linkOpen, linkUrl, requestLink));
        }

        Flush();

        if (Has(RichTextTools.BulletList))
        {
            group.Add(Tool("Bulleted list", BzGlyphs.List, "ul", () => state.Block.Value == "ul", "Control+Shift+8 Meta+Shift+8"));
        }

        if (Has(RichTextTools.OrderedList))
        {
            group.Add(Tool("Numbered list", BzGlyphs.ListNumbers, "ol", () => state.Block.Value == "ol", "Control+Shift+7 Meta+Shift+7"));
        }

        if (Has(RichTextTools.TaskList))
        {
            group.Add(Tool("Task list", BzGlyphs.ListCheck, "task", () => state.Block.Value == "task", "Control+Shift+9 Meta+Shift+9"));
        }

        if (Has(RichTextTools.Quote))
        {
            group.Add(Tool("Quote", BzGlyphs.Blockquote, "quote", () => state.Block.Value == "quote"));
        }

        if (Has(RichTextTools.CodeBlock))
        {
            group.Add(Tool("Code block", BzGlyphs.SourceCode, "codeblock", () => state.Block.Value == "pre"));
        }

        Flush();

        if (Has(RichTextTools.Table))
        {
            group.Add(Tool("Insert table", BzGlyphs.TableIcon, "table"));
        }

        if (Has(RichTextTools.Rule))
        {
            group.Add(Tool("Insert divider", BzGlyphs.Separator, "rule"));
        }

        Flush();

        if (extra is not null)
        {
            group.Add(Div(Attr("data-slot", "rich-text-extra"), Class("flex shrink-0 items-center gap-1"), extra));
            Flush();
        }

        return new BzToolbar
        {
            Overflow = ToolbarOverflow.Scroll,
            ScrollButtons = ToolbarScrollButtons.End,
            Attributes =
            [
                Attr("aria-label", "Formatting"),
                // Phones swipe the row; the scroll chevrons are for mice.
                Class("w-full min-w-0 gap-0.5 rounded-md border-0 bg-transparent p-0 shadow-none pointer-coarse:[&_.bz-toolbar-chevron]:hidden"),
            ],
            ChildContent = new Slot(() => items.ToArray()),
        }.Render();
    }

    private static Content BlockSelect(RichTextState state, Prop<bool> readOnly, Action<string, string?> exec)
    {
        static string Value(string block) => block switch
        {
            "h1" or "h2" or "h3" => block,
            "h4" or "h5" or "h6" => "h3",
            _ => "p",
        };

        return El("select",
            Attr("data-slot", "rich-text-block"),
            Attr("aria-label", "Text style"),
            Attr("disabled", () => readOnly.Value ? "" : null),
            Class(
                "h-8 shrink-0 cursor-pointer rounded-md border-0 bg-transparent ps-2 pe-7 text-sm font-medium text-foreground outline-none " +
                "hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring/50 disabled:opacity-50 pointer-coarse:h-11 " +
                "appearance-none bg-[length:1rem] bg-[right_0.4rem_center] bg-no-repeat rtl:bg-[left_0.4rem_center] " +
                "bg-[url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='none' stroke='%23888' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E\")]"),
            Html.Value(() => Value(state.Block.Value)),
            On("change", e => exec(e.Value ?? "p", null)),
            El("option", Attr("value", "p"), "Paragraph"),
            El("option", Attr("value", "h1"), "Heading 1"),
            El("option", Attr("value", "h2"), "Heading 2"),
            El("option", Attr("value", "h3"), "Heading 3"));
    }

    private static Content LinkTool(
        RichTextState state,
        Prop<bool> readOnly,
        Action<string, string?> exec,
        Signal<bool> linkOpen,
        Signal<string> linkUrl,
        Action<string?> requestLink)
    {
        void Apply()
        {
            var url = (linkUrl.Peek() ?? "").Trim();
            linkOpen.Value = false;
            exec("link", url.Length == 0 ? null : url);
        }

        return new BzPopover
        {
            Open = linkOpen,
            ChildContent = new Slot(() => new Content[]
            {
                new BzPopoverAnchor
                {
                    Attributes = [Class("inline-flex shrink-0")],
                    ChildContent = new Slot(() => new BzToolbarButton
                    {
                        Size = ToggleSize.Sm,
                        Disabled = new Prop<bool>(() => readOnly.Value),
                        FocusableWhenDisabled = true,
                        OnClick = () => requestLink(state.Link.Peek()),
                        Attributes =
                        [
                            Attr("data-command", "link"),
                            Attr("aria-label", "Link"),
                            Attr("title", "Link"),
                            Attr("aria-keyshortcuts", "Control+K Meta+K"),
                            Attr("aria-haspopup", "dialog"),
                            Attr("aria-pressed", () => state.Link.Value is null ? "false" : "true"),
                            Class(ToolClasses),
                        ],
                        ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Link }),
                    }),
                },
                new BzPopoverContent
                {
                    Align = Align.Start,
                    Attributes = [Attr("data-slot", "rich-text-link"), Class("w-[min(20rem,calc(100vw-2rem))]")],
                    ChildContent = new Slot(() => new Content[]
                    {
                        El("form",
                            Class("flex flex-col gap-2"),
                            OnSubmit(_ => Apply()),
                            P(Class("m-0 text-sm font-medium"), "Link address"),
                            new BzInputText
                            {
                                Value = linkUrl,
                                Type = "url",
                                Placeholder = "https://",
                                AutoFocus = true,
                                AutoSelect = true,
                                Attributes =
                                [
                                    Attr("aria-label", "Link address"),
                                    Attr("autocapitalize", "off"),
                                    Attr("data-slot", "rich-text-link-input"),
                                    Class("h-9 rounded-md border border-input bg-transparent px-3 text-base sm:text-sm pointer-coarse:h-11"),
                                ],
                            },
                            Div(Class("flex justify-end gap-2"),
                                When(() => state.Link.Value is not null, () => new BzButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ButtonSize.Sm,
                                    OnClick = () =>
                                    {
                                        linkOpen.Value = false;
                                        exec("unlink", null);
                                    },
                                    Attributes = [Class("pointer-coarse:h-11")],
                                    ChildContent = new Slot(() => "Remove"),
                                }.Render()),
                                new BzButton
                                {
                                    Size = ButtonSize.Sm,
                                    Type = "submit",
                                    Attributes = [Attr("data-slot", "rich-text-link-apply"), Class("pointer-coarse:h-11")],
                                    ChildContent = new Slot(() => "Apply"),
                                })),
                    }),
                },
            }),
        };
    }
}
