// New here (not in upstream Blaizio): rich results in a chat reply (charts, tables, cards), drawn by
// renderers the app registers. BlaizioNw.Ui knows no chart or grid: an app that wants a BzPlot or a
// BzDataGrid in its replies registers it here.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The renderers for <see cref="ViewPart"/>s: a view kind ("chart", "table") and the function that
/// draws its spec. Register on <see cref="Default"/>, or on an instance of your own given to
/// <see cref="BzChat.Views"/>. An unknown kind, a spec of another type, or a renderer that throws
/// renders nothing here and a fallback card in <see cref="BzChatView"/>.
/// </summary>
public sealed class ChatViews
{
    private readonly Dictionary<string, Func<object, Node?>> _renderers = new(StringComparer.Ordinal);

    /// <summary>The registry <see cref="BzChat"/> and <see cref="BzChatView"/> use unless given another.</summary>
    public static ChatViews Default { get; } = new();

    /// <summary>Draws views of <paramref name="kind"/> whose spec is a <typeparamref name="TSpec"/>. A second registration of a kind replaces the first.</summary>
    public ChatViews Register<TSpec>(string kind, Func<TSpec, Node> render)
    {
        if (kind is null)
        {
            throw new ArgumentNullException(nameof(kind));
        }

        if (render is null)
        {
            throw new ArgumentNullException(nameof(render));
        }

        _renderers[kind] = spec => spec is TSpec typed ? render(typed) : null;
        return this;
    }

    /// <summary>A renderer is registered for <paramref name="kind"/>.</summary>
    public bool Has(string kind) => kind is not null && _renderers.ContainsKey(kind);

    /// <summary>Draws the view, or returns null when no renderer takes it (unknown kind, a spec of another type, or the renderer threw).</summary>
    public Node? TryRender(ViewPart part)
    {
        if (part is null || !_renderers.TryGetValue(part.ViewKind, out var render))
        {
            return null;
        }

        try
        {
            return render(part.Spec);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

/// <summary>
/// The card a <see cref="ViewPart"/> is drawn in: a title bar with the title and an Expand button,
/// and a body 20rem high. Expand opens the same view large, in a sheet. A view no renderer in
/// <see cref="Views"/> takes shows a small fallback card ("This view is not available here")
/// instead; it never throws.
/// </summary>
public sealed class BzChatView : Component
{
    /// <summary>The view to draw. Required.</summary>
    public ViewPart? Part { get; set; }

    /// <summary>Where the renderers are. Defaults to <see cref="ChatViews.Default"/>.</summary>
    public ChatViews? Views { get; set; }

    public string ExpandLabel { get; set; } = "Expand";

    public string UnavailableLabel { get; set; } = "This view is not available here";

    internal const string BaseClasses =
        "bz-chat-view flex w-full min-w-0 flex-col overflow-hidden rounded-lg border bg-background text-sm";

    internal const string BarClasses =
        "bz-chat-view-bar flex min-h-9 min-w-0 items-center gap-2 border-b py-1 ps-3 pe-1";

    protected override Node Build()
    {
        var part = Part ?? throw new InvalidOperationException("BzChatView needs a Part.");
        var views = Views ?? ChatViews.Default;
        var title = part.Title is { Length: > 0 } t ? t : part.ViewKind;
        var body = views.TryRender(part);

        if (body is null)
        {
            return Div(
                Attr("data-slot", "chat-view"),
                Attr("data-kind", part.ViewKind),
                Attr("data-available", "false"),
                Primitive.Splat(Attributes, BaseClasses),
                Div(Attr("data-slot", "chat-view-bar"), Class(BarClasses + " pe-3"),
                    Span(Attr("data-slot", "chat-view-title"), Class("min-w-0 truncate text-xs font-medium text-foreground"), title)),
                Div(Attr("data-slot", "chat-view-fallback"), Class("px-3 py-2.5 text-xs text-muted-foreground"), UnavailableLabel));
        }

        var expand = ExpandLabel;
        return Div(
            Attr("data-slot", "chat-view"),
            Attr("data-kind", part.ViewKind),
            Primitive.Splat(Attributes, BaseClasses),
            new BzSheet
            {
                ChildContent = new Slot(() => new Content[]
                {
                    Div(Attr("data-slot", "chat-view-bar"), Class(BarClasses),
                        Span(Attr("data-slot", "chat-view-title"), Class("min-w-0 flex-1 truncate text-xs font-medium text-foreground"), title),
                        new BzSheetTrigger
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ButtonSize.IconSm,
                            Attributes = [Attr("data-slot", "chat-view-expand"), Attr("aria-label", expand + ": " + title), Attr("title", expand), Class("shrink-0 text-muted-foreground hover:text-foreground " + BzChat.TouchIconClasses)],
                            ChildContent = new Slot(() => new BzIcon { Icon = BzGlyphs.Expand }),
                        }),
                    new BzSheetContent
                    {
                        Side = PanelSide.End,
                        Attributes = [Attr("data-slot", "chat-view-sheet"), Class("w-full! gap-0! sm:max-w-3xl!")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetHeader
                            {
                                Attributes = [Class("border-b pe-12")],
                                ChildContent = new Slot(() => new BzSheetTitle { ChildContent = new Slot(() => title) }),
                            },
                            Div(Attr("data-slot", "chat-view-sheet-body"), Class("min-h-0 flex-1 overflow-auto p-4"),
                                views.TryRender(part) ?? Div(Class("text-sm text-muted-foreground"), UnavailableLabel)),
                        }),
                    },
                }),
            }.Render(),
            Div(Attr("data-slot", "chat-view-body"), Class("flex h-80 min-w-0 flex-col justify-center-safe overflow-auto p-3"), body));
    }
}
