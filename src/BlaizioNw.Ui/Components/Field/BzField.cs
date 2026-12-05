using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

// Left out from upstream: the EditForm bridge (For / Name read messages from the ambient
// EditContext and notify it of value changes). NetWasm.UI has no EditContext; a field's validity
// comes from Error, which can be a getter over your own validation state.

public enum FieldOrientation { Vertical, Horizontal, Responsive }

public enum FieldLegendVariant { Legend, Label }

/// <summary>
/// The ids a field's parts share and its validity, for the label, control, description and error.
/// </summary>
public sealed class FieldContext
{
    private readonly Func<IReadOnlyList<string>> _messages;

    internal FieldContext(string itemId, string descriptionId, string errorId, Func<IReadOnlyList<string>> messages)
    {
        ItemId = itemId;
        DescriptionId = descriptionId;
        ErrorId = errorId;
        _messages = messages;
    }

    public string ItemId { get; }

    public string DescriptionId { get; }

    public string ErrorId { get; }

    /// <summary>The validation messages (tracked).</summary>
    public IReadOnlyList<string> Messages => _messages();

    /// <summary>Whether the field has a message (tracked).</summary>
    public bool IsInvalid => Messages.Count > 0;

    /// <summary>The control's <c>aria-describedby</c> (tracked): the description, and the error while invalid.</summary>
    public string DescribedBy => IsInvalid ? DescriptionId + " " + ErrorId : DescriptionId;

    internal static readonly Context<FieldContext?> Context = new("BlaizioNw.Ui.Field", null);

    /// <summary>The field above, or <see langword="null"/>. Call while building.</summary>
    public static FieldContext? Current => Use(Context);
}

/// <summary>
/// One form field: a label, a control, a description and an error, wired together (<c>for</c>,
/// <c>id</c>, <c>aria-describedby</c>, <c>aria-invalid</c>). It is invalid while
/// <see cref="Error"/> is non-empty; <c>data-invalid</c> turns the styles destructive.
/// </summary>
public sealed class BzField : Component
{
    /// <summary>The validation message; non-empty means invalid. Pass a getter to follow your state.</summary>
    public Prop<string?> Error { get; set; }

    public FieldOrientation Orientation { get; set; } = FieldOrientation.Vertical;

    public Prop<bool> Disabled { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses = "bz-field group/field flex w-full";

    internal static string OrientationClasses(FieldOrientation orientation) => orientation switch
    {
        FieldOrientation.Horizontal =>
            "bz-field-orientation-horizontal flex-row items-center has-[>[data-slot=field-content]]:items-start " +
            "*:data-[slot=field-label]:flex-auto has-[>[data-slot=field-content]]:[&>[role=checkbox],[role=radio]]:mt-px",
        FieldOrientation.Responsive =>
            "bz-field-orientation-responsive flex-col *:w-full @md/field-group:flex-row @md/field-group:items-center " +
            "@md/field-group:*:w-auto @md/field-group:has-[>[data-slot=field-content]]:items-start " +
            "@md/field-group:*:data-[slot=field-label]:flex-auto [&>.sr-only]:w-auto [&>.fixed]:w-auto " +
            "@md/field-group:has-[>[data-slot=field-content]]:[&>[role=checkbox],[role=radio]]:mt-px",
        _ => "bz-field-orientation-vertical flex-col *:w-full [&>.sr-only]:w-auto [&>.fixed]:w-auto",
    };

    protected override Node Build()
    {
        var baseId = UseId("bz-field");
        var error = Error;
        var disabled = Disabled;
        var ctx = new FieldContext(baseId + "-item", baseId + "-description", baseId + "-error",
            () => string.IsNullOrEmpty(error.Value) ? Array.Empty<string>() : new[] { error.Value! });
        Provide(FieldContext.Context, ctx);
        return Div(
            Attr("role", "group"),
            Attr("data-slot", "field"),
            Attr("data-orientation", BzButton.Kebab(Orientation)),
            Attr("data-invalid", () => ctx.IsInvalid ? "true" : null),
            Attr("data-disabled", () => disabled.Value ? "true" : null),
            Primitive.Splat(Attributes, Tw.Merge(BaseClasses, OrientationClasses(Orientation))),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// Hands the field's accessibility attributes (<c>id</c>, <c>aria-describedby</c>,
/// <c>aria-invalid</c>) to the control you render, which puts them on itself:
/// <c>new BzFieldControl { ChildContent = new(p =&gt; Input(Spread(p.Attributes))) }</c>.
/// </summary>
public sealed class BzFieldControl : Component
{
    public Slot<BzRenderProps>? ChildContent { get; set; }

    protected override Node Build()
    {
        var field = FieldContext.Current;
        Content[] attrs = field is null
            ? []
            :
            [
                Attr("id", field.ItemId),
                Attr("aria-describedby", () => field.DescribedBy),
                Attr("aria-invalid", () => field.IsInvalid ? "true" : null),
            ];
        var child = ChildContent;
        return Contents.Of([], child is null ? null : new Slot(() => child.With(new BzRenderProps(attrs))));
    }
}

/// <summary>A <see cref="BzLabel"/> whose <c>for</c> is the field's control.</summary>
public sealed class BzFieldLabel : Component
{
    /// <summary>Overrides the labelled control's id.</summary>
    public string? For { get; set; }

    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-field-label group/field-label peer/field-label flex w-fit " +
        "has-[>[data-slot=field]]:w-full has-[>[data-slot=field]]:flex-col";

    protected override Node Build() => new BzLabel
    {
        For = For ?? FieldContext.Current?.ItemId,
        ChildContent = ChildContent,
        Attributes = [Class(BaseClasses), Attr("data-slot", "field-label"), Splat(Attributes)],
    }.Render();
}

/// <summary>A title that is not a <c>&lt;label&gt;</c> (beside a description); shares the label's layout.</summary>
public sealed class BzFieldTitle : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "field-label", "bz-field-title flex w-fit items-center", Attributes, ChildContent);
}

/// <summary>Helper text; the control points at it with <c>aria-describedby</c>.</summary>
public sealed class BzFieldDescription : Component
{
    public Slot? ChildContent { get; set; }

    internal const string BaseClasses =
        "bz-field-description leading-normal font-normal group-has-data-horizontal/field:text-balance " +
        "last:mt-0 nth-last-2:-mt-1 [&>a]:underline [&>a]:underline-offset-4 [&>a:hover]:text-primary";

    protected override Node Build()
    {
        var id = FieldContext.Current?.DescriptionId;
        return SimplePart.Render("p", "field-description", BaseClasses, Attributes, ChildContent, null,
            id is null ? Spread() : Attr("id", id));
    }
}

/// <summary>
/// The field's errors (<c>role="alert"</c>): one message as text, several as a list, your own
/// content over both; nothing while the field is valid.
/// </summary>
public sealed class BzFieldError : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var field = FieldContext.Current;
        var (attrs, child) = (Attributes, ChildContent);
        IReadOnlyList<string> Messages() => field is { IsInvalid: true } ? field.Messages.Distinct().ToList() : Array.Empty<string>();
        return Contents.Of([], new Slot(() => When(
            () => child is not null || Messages().Count > 0,
            () => Div(
                Attr("role", "alert"),
                Attr("data-slot", "field-error"),
                field is null ? Spread() : Attr("id", field.ErrorId),
                Primitive.Splat(attrs, "bz-field-error font-normal"),
                child is not null
                    ? child
                    : When(
                        () => Messages().Count == 1,
                        () => Contents.Of([], new Slot(() => Text(() => Messages().FirstOrDefault() ?? ""))),
                        () => Ul(Class("ms-4 flex list-disc flex-col gap-1"),
                            Each(Messages, m => m, m => Li(Text(m)))))))));
    }
}

/// <summary>Stacks fields; the container the responsive orientation measures.</summary>
public sealed class BzFieldGroup : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "field-group", "bz-field-group group/field-group @container/field-group flex w-full flex-col", Attributes, ChildContent);
}

/// <summary>Title and description beside a control in a horizontal field.</summary>
public sealed class BzFieldContent : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("div", "field-content", "bz-field-content group/field-content flex flex-1 flex-col leading-snug", Attributes, ChildContent);
}

/// <summary>A <c>&lt;fieldset&gt;</c> grouping related fields under a <see cref="BzFieldLegend"/>.</summary>
public sealed class BzFieldSet : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("fieldset", "field-set", "bz-field-set flex flex-col", Attributes, ChildContent);
}

/// <summary>The caption of a field set.</summary>
public sealed class BzFieldLegend : Component
{
    public FieldLegendVariant Variant { get; set; } = FieldLegendVariant.Legend;

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        SimplePart.Render("legend", "field-legend", "bz-field-legend", Attributes, ChildContent, null,
            Attr("data-variant", BzButton.Kebab(Variant)));
}

/// <summary>A rule between fields, optionally with centred text over it ("Or continue with").</summary>
public sealed class BzFieldSeparator : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var child = ChildContent;
        return Div(
            Attr("data-slot", "field-separator"),
            Attr("data-content", child is not null ? "true" : "false"),
            Primitive.Splat(Attributes, "bz-field-separator relative"),
            new BzSeparator { Attributes = [Class("absolute inset-0 top-1/2")] },
            child is null
                ? Spread()
                : Span(Class("bz-field-separator-content relative mx-auto block w-fit bg-background"), Attr("data-slot", "field-separator-content"), child));
    }
}
