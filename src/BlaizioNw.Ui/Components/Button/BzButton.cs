using System;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

public enum ButtonVariant { Default, Destructive, Success, Warning, Info, Outline, Secondary, Accent, Ghost, Link }

public enum ButtonSize { Default, Xs, Sm, Lg, Icon, IconXs, IconSm, IconLg }

/// <summary>
/// Styled button: a native <c>&lt;button&gt;</c> with Blaizio's variants and sizes. The look comes
/// from the style sheet (<c>bz-button-variant-*</c>, <c>bz-button-size-*</c>); the component carries
/// only structure and the <c>data-variant</c> / <c>data-size</c> hooks.
/// </summary>
public sealed class BzButton : Component
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    public ButtonSize Size { get; set; } = ButtonSize.Default;

    /// <summary>Disables the button.</summary>
    public Prop<bool> Disabled { get; set; }

    /// <summary>Shows a spinner and disables the button while an action runs (<c>aria-busy</c>).</summary>
    public Prop<bool> Loading { get; set; }

    /// <summary>The <c>type</c> attribute; <c>button</c> unless set.</summary>
    public string Type { get; set; } = "button";

    /// <summary>Raised on click; not while disabled or loading.</summary>
    public Action? OnClick { get; set; }

    /// <summary>Render your own element (a link) with the button's attributes and classes.</summary>
    public Slot<BzRenderProps>? RenderAs { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-button group/button inline-flex shrink-0 items-center justify-center whitespace-nowrap " +
        "transition-all outline-none select-none disabled:pointer-events-none disabled:opacity-50 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0";

    internal static string VariantClasses(ButtonVariant variant) => variant switch
    {
        ButtonVariant.Destructive => "bz-button-variant-destructive",
        ButtonVariant.Success => "bz-button-variant-success",
        ButtonVariant.Warning => "bz-button-variant-warning",
        ButtonVariant.Info => "bz-button-variant-info",
        ButtonVariant.Outline => "bz-button-variant-outline",
        ButtonVariant.Secondary => "bz-button-variant-secondary",
        ButtonVariant.Accent => "bz-button-variant-accent",
        ButtonVariant.Ghost => "bz-button-variant-ghost",
        ButtonVariant.Link => "bz-button-variant-link",
        _ => "bz-button-variant-default",
    };

    internal static string SizeClasses(ButtonSize size) => size switch
    {
        ButtonSize.Xs => "bz-button-size-xs",
        ButtonSize.Sm => "bz-button-size-sm",
        ButtonSize.Lg => "bz-button-size-lg",
        ButtonSize.Icon => "bz-button-size-icon",
        ButtonSize.IconXs => "bz-button-size-icon-xs",
        ButtonSize.IconSm => "bz-button-size-icon-sm",
        ButtonSize.IconLg => "bz-button-size-icon-lg",
        _ => "bz-button-size-default",
    };

    internal static string Kebab(Enum value)
    {
        var s = value.ToString();
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            if (char.IsUpper(s[i]) && i > 0)
            {
                sb.Append('-');
            }

            sb.Append(char.ToLowerInvariant(s[i]));
        }

        return sb.ToString();
    }

    protected override Node Build()
    {
        var disabled = Disabled;
        var loading = Loading;
        var onClick = OnClick;
        bool Inert() => disabled.Value || loading.Value;
        var asOther = RenderAs is not null;
        Content[] attrs =
        [
            Attr("data-slot", "button"),
            Attr("data-variant", Kebab(Variant)),
            Attr("data-size", Kebab(Size)),
            Attr("data-loading", () => loading.Value ? "" : null),
            Attr("aria-busy", () => loading.Value ? "true" : null),
            asOther ? Spread() : Attr("type", Type),
            asOther ? Attr("aria-disabled", () => Inert() ? "true" : null) : Attr("disabled", () => Inert() ? "" : null),
            asOther ? Attr("data-disabled", () => Inert() ? "" : null) : Spread(),
            Primitive.Splat(Attributes, Tw.Merge(BaseClasses, VariantClasses(Variant), SizeClasses(Size))),
            Html.OnClick(() =>
            {
                if (!Inert())
                {
                    onClick?.Invoke();
                }
            }),
        ];
        var child = ChildContent;
        // The label stays beside the spinner, so the button keeps its width while the action runs.
        Content content = new Slot(() => new Content[]
        {
            When(() => loading.Value, () => BzSpinner.Render(BzGlyphs.Loader2, "Loading", [Attr("data-icon", "inline-start")])),
            child is null ? Spread() : child,
        });
        return Primitive.Render("button", attrs, content, RenderAs);
    }
}
