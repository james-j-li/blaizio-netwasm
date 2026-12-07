// Not in upstream Blaizio: the app-wide command palette, wired up. BzCommandDialog is the bare
// surface; this adds what every app re-builds on top of it: a page-wide Ctrl/Cmd+K, commands as
// data (go to a page or run an action), recently used commands while the search is empty, and the
// search-field-shaped button that opens it from the top bar. Also the "?" keyboard-shortcuts sheet.
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// One entry of a <see cref="BzCommandPalette"/>: it goes to <see cref="Href"/> (in the app) and/or
/// runs <see cref="Run"/>. <see cref="Label"/> must be unique in the palette.
/// </summary>
public sealed record PaletteCommand(string Label, string Group = "Commands")
{
    public string? Href { get; init; }

    public Action? Run { get; init; }

    public Icon? Icon { get; init; }

    /// <summary>A key combo shown at the trailing edge (<c>"mod+shift+p"</c>). Display only.</summary>
    public string? Shortcut { get; init; }

    /// <summary>Quiet text at the trailing edge when there is no shortcut (a path, a type).</summary>
    public string? Hint { get; init; }

    /// <summary>Extra words the search matches.</summary>
    public IReadOnlyList<string> Keywords { get; init; } = [];
}

/// <summary>
/// A command palette for the whole app: a dialog opened with <see cref="Hotkey"/> (Ctrl/Cmd+K) from
/// anywhere, listing <see cref="Commands"/> by group and filtering as you type. Enter goes to the
/// command's page or runs it. While the search is empty the last few commands used come first.
/// Render one, near the root; share <see cref="Open"/> with a <see cref="BzSearchTrigger"/>.
/// </summary>
public sealed class BzCommandPalette : Component
{
    public IReadOnlyList<PaletteCommand> Commands { get; set; } = [];

    /// <summary>Whether the palette is open. Pass one to open it from elsewhere.</summary>
    public Signal<bool>? Open { get; set; }

    /// <summary>The page-wide combo that toggles it; <see langword="null"/> for none.</summary>
    public string? Hotkey { get; set; } = "mod+k";

    public string Placeholder { get; set; } = "Type a command or search...";

    public string EmptyText { get; set; } = "No results found.";

    public string Title { get; set; } = "Command palette";

    /// <summary>How many recent commands to list while the search is empty; 0 for none.</summary>
    public int RecentLimit { get; set; } = 3;

    protected override Node Build()
    {
        var open = Open ?? new Signal<bool>(false);
        var commands = Commands;
        var search = new Signal<string?>("");
        var recent = new Signal<List<string>>([]);
        var limit = RecentLimit;
        var (placeholder, emptyText) = (Placeholder, EmptyText);

        // A fresh search each time it opens.
        _ = new Effect(() =>
        {
            if (open.Value)
            {
                search.Value = "";
            }
        });

        if (Hotkey is { } hotkey)
        {
            var scripts = BzScripts.Current;
            IBzScriptHandle? handle = null;
            OnMount(() => handle = scripts.Create("hotkeys", "createHotkey", new BzArgs()
                .String(hotkey)
                .Ref(new BzCallbacks((method, _) =>
                {
                    if (method == "OnHotkey")
                    {
                        open.Value = !open.Peek();
                    }
                }))
                .Bool(true)
                .Bool(false)
                .Bool(true)));
            OnCleanup(() => handle?.Dispose());
        }

        void Execute(PaletteCommand command)
        {
            open.Value = false;
            if (limit > 0)
            {
                var list = recent.Peek().Where(l => l != command.Label).ToList();
                list.Insert(0, command.Label);
                recent.Value = list.Take(limit).ToList();
            }

            command.Run?.Invoke();
            if (command.Href is { } href)
            {
                BzNav.Go(href);
            }
        }

        Content Item(PaletteCommand command, string valuePrefix) => new BzCommandItem
        {
            Value = valuePrefix + command.Label,
            Keywords = command.Keywords.Concat([command.Group]).ToArray(),
            OnSelect = _ => Execute(command),
            Attributes = [Attr("data-slot", "palette-item")],
            ChildContent = new Slot(() => new Content[]
            {
                command.Icon is { } icon ? new BzIcon { Icon = icon }.Render() : Spread(),
                Span(Class("truncate"), command.Label),
                command.Shortcut is { } combo
                    ? new BzCommandShortcut { ChildContent = new Slot(() => new BzKbd { Key = combo }) }.Render()
                    : command.Hint is { } hint
                        ? Span(Class("ms-auto truncate ps-4 text-xs text-muted-foreground"), hint)
                        : Spread(),
            }),
        };

        var groups = commands.GroupBy(c => c.Group).ToArray();
        return new BzCommandDialog
        {
            Open = open,
            Title = Title,
            Search = search,
            Loop = true,
            Attributes = [Attr("data-slot", "command-palette"), Splat(Attributes)],
            ChildContent = new Slot(() => new Content[]
            {
                new BzCommandInput { Placeholder = placeholder },
                new BzCommandList
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzCommandEmpty { ChildContent = new Slot(() => emptyText) },
                        When(
                            () => string.IsNullOrEmpty(search.Value) && recent.Value.Count > 0,
                            () => new BzCommandGroup
                            {
                                Heading = "Recent",
                                Attributes = [Attr("data-slot", "palette-recent")],
                                ChildContent = new Slot(() => recent.Value
                                    .Select(label => commands.FirstOrDefault(c => c.Label == label))
                                    .Where(c => c is not null)
                                    .Select(c => Item(c!, "recent: "))
                                    .ToArray()),
                            }.Render()),
                        Spread(groups.Select(g => (Content)new BzCommandGroup
                        {
                            Heading = g.Key,
                            ChildContent = new Slot(() => g.Select(c => Item(c, "")).ToArray()),
                        }).ToArray()),
                    }),
                },
                Div(Class("flex items-center gap-3 border-t border-border/70 px-3 py-2 text-xs text-muted-foreground"),
                    Span(Class("inline-flex items-center gap-1"), new BzKbd { ChildContent = new Slot(() => "↑") }, new BzKbd { ChildContent = new Slot(() => "↓") }, " to move"),
                    Span(Class("inline-flex items-center gap-1"), new BzKbd { ChildContent = new Slot(() => "Enter") }, " to select"),
                    Span(Class("ms-auto inline-flex items-center gap-1"), new BzKbd { ChildContent = new Slot(() => "Esc") }, " to close")),
            }),
        }.Render();
    }
}

/// <summary>
/// A button shaped like a search field that opens a <see cref="BzCommandPalette"/>, with its combo
/// on the trailing edge. <see cref="Compact"/> draws only the magnifier (a narrow top bar).
/// </summary>
public sealed class BzSearchTrigger : Component
{
    public Signal<bool>? Open { get; set; }

    public string Placeholder { get; set; } = "Search...";

    /// <summary>The combo shown in the chip; the palette owns the binding.</summary>
    public string? Hotkey { get; set; } = "mod+k";

    public bool Compact { get; set; }

    protected override Node Build()
    {
        var open = Open;
        if (Compact)
        {
            return new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                OnClick = () => { if (open is not null) open.Value = true; },
                Attributes = [Attr("data-slot", "search-trigger"), Attr("aria-label", Placeholder), Splat(Attributes)],
                ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Search }),
            }.Render();
        }

        var hotkey = Hotkey;
        return Button(
            Attr("type", "button"),
            Attr("data-slot", "search-trigger"),
            On("click", () => { if (open is not null) open.Value = true; }),
            Primitive.Splat(Attributes,
                "bz-search-trigger inline-flex h-8 w-full min-w-0 items-center gap-2 rounded-md border border-border/80 bg-muted/40 " +
                "px-2.5 text-sm text-muted-foreground outline-none transition-colors hover:bg-muted hover:text-foreground " +
                "focus-visible:ring-2 focus-visible:ring-ring/50 sm:w-64"),
            new BzIcon { Icon = BzGlyphs.Search, Attributes = [Class("size-4 shrink-0")] },
            Span(Class("flex-1 truncate text-start"), Placeholder),
            hotkey is null ? Spread() : new BzKbd { Key = hotkey, Attributes = [Class("hidden sm:inline-flex")] }.Render());
    }
}

/// <summary>A titled list of shortcuts in a <see cref="BzShortcutsDialog"/>.</summary>
public sealed record ShortcutGroup(string Title, Shortcut[] Shortcuts);

/// <summary>One shortcut: its combo (<c>"mod+k"</c>) and what it does.</summary>
public sealed record Shortcut(string Keys, string Label);

/// <summary>
/// The keyboard-shortcuts sheet: a dialog listing the app's shortcuts by group, opened with
/// <see cref="Hotkey"/> (<c>?</c>) from anywhere outside a text field.
/// </summary>
public sealed class BzShortcutsDialog : Component
{
    public ShortcutGroup[] Groups { get; set; } = [];

    public Signal<bool>? Open { get; set; }

    public string? Hotkey { get; set; } = "shift+?";

    public string Title { get; set; } = "Keyboard shortcuts";

    protected override Node Build()
    {
        var open = Open ?? new Signal<bool>(false);
        var (groups, title) = (Groups, Title);
        if (Hotkey is { } hotkey)
        {
            var scripts = BzScripts.Current;
            IBzScriptHandle? handle = null;
            OnMount(() => handle = scripts.Create("hotkeys", "createHotkey", new BzArgs()
                .String(hotkey)
                .Ref(new BzCallbacks((method, _) =>
                {
                    if (method == "OnHotkey")
                    {
                        open.Value = !open.Peek();
                    }
                }))
                .Bool(true)
                .Bool(false)
                .Bool(true)));
            OnCleanup(() => handle?.Dispose());
        }

        return new BzDialog
        {
            Open = open,
            ChildContent = new Slot(() => new BzDialogContent
            {
                Attributes = [Attr("data-slot", "shortcuts-dialog"), Class("sm:max-w-lg"), Splat(Attributes)],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDialogHeader
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzDialogTitle { ChildContent = new Slot(() => title) },
                            new BzDialogDescription { ChildContent = new Slot(() => "Press ? at any time to see this list.") },
                        }),
                    },
                    Div(Class("grid max-h-[60vh] gap-5 overflow-y-auto"),
                        Spread(groups.Select(g => (Content)Section(
                            H3(Class("mt-0 mb-2 text-xs font-medium uppercase tracking-wide text-muted-foreground"), g.Title),
                            Ul(Class("m-0 list-none divide-y divide-border/60 p-0"),
                                Spread(g.Shortcuts.Select(s => (Content)Li(Class("flex items-center justify-between gap-4 py-2 text-sm"),
                                    Span(s.Label),
                                    new BzKbd { Key = s.Keys })).ToArray())))).ToArray())),
                }),
            }),
        }.Render();
    }
}
