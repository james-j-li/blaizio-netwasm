using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class FieldSection
{
    public const string Title = "Field";

    public static Node Build()
    {
        var email = new Signal<string>("not-an-email");
        string? Error() => email.Value.Contains('@') ? null : "Enter an email address.";
        const string input = "padding:.5rem;border:1px solid var(--input);border-radius:var(--radius);background:transparent;color:inherit";
        return Div(Style("max-width:24rem"),
            new BzFieldSet
            {
                ChildContent = new Slot(() => new Content[]
                {
                    new BzFieldLegend { ChildContent = new Slot(() => "Account") },
                    new BzFieldGroup
                    {
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzField
                            {
                                Error = new Prop<string?>(Error),
                                Attributes = [Id("email-field")],
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzFieldLabel { ChildContent = new Slot(() => "Email") },
                                    new BzFieldControl
                                    {
                                        ChildContent = new Slot<BzRenderProps>(p => Input(Spread(p.Attributes), Style(input), Spread(Bind(email)))),
                                    },
                                    new BzFieldDescription { ChildContent = new Slot(() => "We never share it.") },
                                    new BzFieldError(),
                                }),
                            },
                            new BzFieldSeparator { ChildContent = new Slot(() => "Or") },
                            new BzField
                            {
                                Orientation = FieldOrientation.Horizontal,
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzFieldControl { ChildContent = new Slot<BzRenderProps>(p => Input(Type("checkbox"), Spread(p.Attributes))) },
                                    new BzFieldContent
                                    {
                                        ChildContent = new Slot(() => new Content[]
                                        {
                                            new BzFieldLabel { ChildContent = new Slot(() => "Subscribe") },
                                            new BzFieldDescription { ChildContent = new Slot(() => "A short note once a month.") },
                                        }),
                                    },
                                }),
                            },
                        }),
                    },
                }),
            });
    }
}
