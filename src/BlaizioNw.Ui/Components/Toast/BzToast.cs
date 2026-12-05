// Port of Blaizio.Ui/Components/Toast (BzToastProvider). Left out: BlaizioOptions defaults (the
// provider's own properties carry them).
using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The styled host for <see cref="IToastService"/>: put one on the page (at the app root, so it
/// outlives navigation). Each toast gets its type icon (or a custom one, or the loading spinner), the
/// title and description, and the optional cancel, action and close buttons; stacking, swiping and
/// timing are ts/toast.ts's.
/// </summary>
public sealed class BzToastProvider : Component
{
    public ToastPosition Position { get; set; } = ToastPosition.BottomRight;

    public int VisibleToasts { get; set; } = 3;

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4);

    public bool CloseButton { get; set; }

    public bool RichColors { get; set; }

    /// <summary>Replaces the 12-bar spinner of loading toasts. A toast's own icon still wins.</summary>
    public Slot? LoadingIcon { get; set; }

    public string AriaLabel { get; set; } = "Notifications";

    /// <summary>The close button's name for screen readers.</summary>
    public string CloseLabel { get; set; } = "Close notification";

    protected override Node Build()
    {
        var store = TryInject<ToastStore>(out var s) ? s : ToastStore.Shared;
        var loadingIcon = LoadingIcon;
        var closeLabel = CloseLabel;
        return new BaseToastProvider
        {
            Position = Position,
            VisibleToasts = VisibleToasts,
            Duration = Duration,
            CloseButton = CloseButton,
            RichColors = RichColors,
            AriaLabel = AriaLabel,
            ListClass = "bz-toaster",
            ToastClass = "bz-toast",
            Attributes = Attributes,
            ChildContent = new Slot<ToastRenderContext>(ctx =>
            {
                var data = ctx.Data;
                var id = ctx.Instance.Id;
                var showIcon = data.ShowIcon && (data.Icon is not null || data.Type != ToastType.Normal);
                return new Content[]
                {
                    showIcon ? Div(Class("bz-toast-icon"), Icon(data, loadingIcon)) : Spread(),
                    Div(Class("bz-toast-content"),
                        Div(Class("bz-toast-title"), data.TitleContent is { } title ? title : Text(data.Title ?? "")),
                        data.DescriptionContent is not null || !string.IsNullOrEmpty(data.Description)
                            ? Div(Class("bz-toast-description"), data.DescriptionContent is { } d ? d : Text(data.Description!))
                            : Spread()),
                    data.Cancel is { } cancel
                        ? Button(Attr("type", "button"), Class("bz-toast-cancel"), Attr("data-cancel", ""), OnClick(() =>
                        {
                            cancel.OnClick();
                            if (data.Dismissible)
                            {
                                store.Dismiss(id);
                            }
                        }), cancel.Label)
                        : Spread(),
                    data.Action is { } action
                        ? Button(Attr("type", "button"), Class("bz-toast-action"), Attr("data-action", ""), OnClick(() =>
                        {
                            action.OnClick();
                            store.Dismiss(id);
                        }), action.Label)
                        : Spread(),
                    // Last in the row and in the DOM: reading and tab order match what is seen.
                    ctx.CloseButton
                        ? Button(Attr("type", "button"), Class("bz-toast-close"), Attr("data-close-button", ""), Attr("aria-label", closeLabel),
                            OnClick(() => store.Dismiss(id)), new BzIcon { Icon = BzGlyphs.X })
                        : Spread(),
                };
            }),
        }.Render();
    }

    private static Content Icon(ToastData data, Slot? loadingIcon)
    {
        if (data.Icon is { } custom)
        {
            return custom;
        }

        if (data.Type == ToastType.Loading)
        {
            if (loadingIcon is not null)
            {
                return loadingIcon;
            }

            var bars = new Content[12];
            for (var i = 0; i < bars.Length; i++)
            {
                bars[i] = Span(Class("bz-toast-spinner-bar"));
            }

            return Span(Class("bz-toast-spinner"), Attr("aria-hidden", "true"), Span([Class("bz-toast-spinner-spin"), .. bars]));
        }

        return new BzIcon
        {
            Icon = data.Type switch
            {
                ToastType.Success => BzGlyphs.CircleCheck,
                ToastType.Info => BzGlyphs.InfoCircle,
                ToastType.Warning => BzGlyphs.AlertTriangle,
                _ => BzGlyphs.AlertCircle,
            },
        };
    }
}
