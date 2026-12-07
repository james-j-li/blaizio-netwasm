// Not in upstream Blaizio: the two menus that bracket an app's sidebar. The workspace (team,
// project, organisation) switcher at the top, as in Vercel and Linear, and the account menu at the
// bottom. Both are BzDropdownMenu under a large sidebar row, so they collapse to an icon with the
// rail and open beside it.
using System;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>One choice of a <see cref="BzScopeSwitcher"/>.</summary>
public sealed record ScopeOption(string Id, string Name, string? Detail = null)
{
    /// <summary>The tile's letters: up to two initials of the name unless set.</summary>
    public string Initials { get; init; } = InitialsOf(Name);

    /// <summary>Up to two capital initials of a name (<c>Acme Inc</c> → <c>AI</c>, <c>acme</c> → <c>AC</c>).</summary>
    public static string InitialsOf(string name)
    {
        var words = name.Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpperInvariant(),
            _ => string.Concat(words.Take(2).Select(w => char.ToUpperInvariant(w[0]))),
        };
    }
}

/// <summary>
/// The workspace switcher at the top of a sidebar: the current <see cref="ScopeOption"/> as a tile, name
/// and detail, and a menu of the others plus an optional "add" action. Put it in a
/// <see cref="BzSidebarHeader"/>.
/// </summary>
public sealed class BzScopeSwitcher : Component
{
    public ScopeOption[] Scopes { get; set; } = [];

    /// <summary>The selected scope's <see cref="ScopeOption.Id"/>; the first scope when unset.</summary>
    public Signal<string>? Selected { get; set; }

    public Action<ScopeOption>? OnSelect { get; set; }

    /// <summary>The heading over the list.</summary>
    public string Label { get; set; } = "Workspaces";

    /// <summary>With <see cref="OnAdd"/>, the last row of the menu.</summary>
    public string AddLabel { get; set; } = "Add workspace";

    public Action? OnAdd { get; set; }

    protected override Node Build()
    {
        var scopes = Scopes;
        var selected = Selected ?? new Signal<string>(scopes.Length > 0 ? scopes[0].Id : "");
        var (onSelect, onAdd, label, addLabel) = (OnSelect, OnAdd, Label, AddLabel);
        ScopeOption? Current() => scopes.FirstOrDefault(s => s.Id == selected.Value) ?? scopes.FirstOrDefault();

        return new BzSidebarMenu
        {
            Attributes = [Attr("data-slot", "scope-switcher"), Class("m-0 list-none p-0"), Splat(Attributes)],
            ChildContent = new Slot(() => new BzSidebarMenuItem
            {
                ChildContent = new Slot(() => new BzDropdownMenu
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDropdownMenuTrigger
                        {
                            RenderAs = new Slot<BzRenderProps>(p => new BzSidebarMenuButton
                            {
                                Size = SidebarMenuButtonSize.Lg,
                                Attributes = [Splat(p.Attributes), Class("data-[state=open]:bg-sidebar-accent")],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    Tile(() => Current()?.Initials ?? "?", "size-8 text-xs"),
                                    Div(Class("grid flex-1 text-start leading-tight"),
                                        Span(Attr("data-slot", "scope-name"), Class("truncate text-sm font-medium"), Text(() => Current()?.Name ?? "")),
                                        Span(Class("truncate text-xs text-muted-foreground"), Text(() => Current()?.Detail ?? ""))),
                                    new BzIcon { Icon = BzGlyphs.Selector, Attributes = [Class("ms-auto size-4 text-muted-foreground")] },
                                }),
                            }),
                        },
                        new BzDropdownMenuContent
                        {
                            Align = Align.Start,
                            SideOffset = 4,
                            Attributes = [Class("min-w-56")],
                            ChildContent = new Slot(() => new Content[]
                            {
                                new BzDropdownMenuLabel { Attributes = [Class("text-xs text-muted-foreground")], ChildContent = new Slot(() => label) },
                                Spread(scopes.Select(scope => (Content)new BzDropdownMenuItem
                                {
                                    Attributes = [Attr("data-scope", scope.Id), Class("gap-2 p-2")],
                                    OnSelect = _ =>
                                    {
                                        selected.Value = scope.Id;
                                        onSelect?.Invoke(scope);
                                    },
                                    ChildContent = new Slot(() => new Content[]
                                    {
                                        Tile(() => scope.Initials, "size-6 text-[10px]"),
                                        Span(Class("flex-1 truncate"), scope.Name),
                                        When(() => selected.Value == scope.Id,
                                            () => new BzIcon { Icon = BzGlyphs.Check, Attributes = [Class("size-4 text-primary")] }.Render()),
                                    }),
                                }).ToArray()),
                                onAdd is null ? Spread() : Spread(
                                    new BzDropdownMenuSeparator().Render(),
                                    new BzDropdownMenuItem
                                    {
                                        Attributes = [Class("gap-2 p-2")],
                                        OnSelect = _ => onAdd(),
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            Span(Class("flex size-6 items-center justify-center rounded-md border border-dashed border-border"),
                                                new BzIcon { Icon = BzGlyphs.Plus, Attributes = [Class("size-3.5")] }),
                                            Span(Class("text-muted-foreground"), addLabel),
                                        }),
                                    }.Render()),
                            }),
                        },
                    }),
                }),
            }),
        }.Render();
    }

    /// <summary>The square, primary-tinted letter tile that stands for a workspace.</summary>
    internal static Node Tile(Func<string> letters, string size) => Span(
        Attr("data-slot", "scope-tile"),
        Attr("aria-hidden", "true"),
        Class("flex shrink-0 items-center justify-center rounded-md bg-primary font-semibold text-primary-foreground " + size),
        Text(letters));
}

/// <summary>
/// The signed-in account at the foot of a sidebar: avatar, name and email, opening a menu of
/// <see cref="ChildContent"/> (<see cref="BzDropdownMenuItem"/>s: profile, settings, sign out).
/// With <see cref="Compact"/>, only the avatar (for a top bar).
/// </summary>
public sealed class BzUserMenu : Component
{
    public string Name { get; set; } = "";

    public string? Email { get; set; }

    public string? AvatarSrc { get; set; }

    public bool Compact { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var (name, email, src, child) = (Name, Email, AvatarSrc, ChildContent);
        var initials = ScopeOption.InitialsOf(name);

        Node Avatar(string classes) => new BzAvatar
        {
            Size = AvatarSize.Sm,
            Attributes = [Class(classes)],
            ChildContent = new Slot(() => new Content[]
            {
                src is null ? Spread() : new BzAvatarImage { Src = src, Alt = name }.Render(),
                new BzAvatarFallback { ChildContent = new Slot(() => initials) },
            }),
        }.Render();

        Node Menu() => new BzDropdownMenuContent
        {
            Align = Align.End,
            Side = Compact ? Side.Bottom : Side.Top,
            SideOffset = 6,
            Attributes = [Class("min-w-56")],
            ChildContent = new Slot(() => new Content[]
            {
                new BzDropdownMenuLabel
                {
                    Attributes = [Class("font-normal")],
                    ChildContent = new Slot(() => Div(Class("flex items-center gap-2"),
                        Avatar("rounded-lg"),
                        Div(Class("grid min-w-0 leading-tight"),
                            Span(Class("truncate text-sm font-medium"), name),
                            email is null ? Spread() : Span(Class("truncate text-xs text-muted-foreground"), email)))),
                },
                child is null ? Spread() : Spread(new BzDropdownMenuSeparator().Render(), child),
            }),
        }.Render();

        if (Compact)
        {
            return new BzDropdownMenu
            {
                Attributes = [Attr("data-slot", "user-menu"), Splat(Attributes)],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzDropdownMenuTrigger
                    {
                        RenderAs = new Slot<BzRenderProps>(p => Button(Attr("type", "button"), Spread(p.Attributes),
                            Attr("aria-label", "Account: " + name),
                            Class("inline-flex rounded-full outline-none focus-visible:ring-2 focus-visible:ring-ring/50"),
                            Avatar("size-7"))),
                    },
                    Menu(),
                }),
            }.Render();
        }

        return new BzSidebarMenu
        {
            Attributes = [Attr("data-slot", "user-menu"), Class("m-0 list-none p-0"), Splat(Attributes)],
            ChildContent = new Slot(() => new BzSidebarMenuItem
            {
                ChildContent = new Slot(() => new BzDropdownMenu
                {
                    ChildContent = new Slot(() => new Content[]
                    {
                        new BzDropdownMenuTrigger
                        {
                            RenderAs = new Slot<BzRenderProps>(p => new BzSidebarMenuButton
                            {
                                Size = SidebarMenuButtonSize.Lg,
                                Attributes = [Splat(p.Attributes), Class("data-[state=open]:bg-sidebar-accent")],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    Avatar("rounded-lg"),
                                    Div(Class("grid flex-1 text-start leading-tight"),
                                        Span(Class("truncate text-sm font-medium"), name),
                                        email is null ? Spread() : Span(Class("truncate text-xs text-muted-foreground"), email)),
                                    new BzIcon { Icon = BzGlyphs.Selector, Attributes = [Class("ms-auto size-4 text-muted-foreground")] },
                                }),
                            }),
                        },
                        Menu(),
                    }),
                }),
            }),
        }.Render();
    }
}
