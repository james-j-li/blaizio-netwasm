using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Demos;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>
/// A scheduler demo's controls (Scheduling.Demos describes them without a UI library), as Blaizio
/// components: a <see cref="DemoToggle"/> is a <see cref="BzSwitch"/>, a <see cref="DemoChoice"/> a
/// <see cref="BzSegmentedControl"/> (a <see cref="BzSelect"/> past five options), a <see cref="DemoAction"/>
/// a <see cref="BzButton"/>, a <see cref="DemoText"/> a <see cref="BzInputText"/>, a <see cref="DemoSlider"/> a
/// <see cref="BzSlider"/> and a <see cref="DemoLink"/> a link drawn as a button. Each carries
/// <c>data-control</c> with the control's key. The demo's state lives in its own signals: each control
/// keeps a signal of its own in step with it (an effect), and writes through the control's Set.
/// </summary>
internal static class SchedulerDemoControls
{
    public static Node Render(DemoControl control, bool inMenu = false) => control switch
    {
        DemoToggle t => Toggle(t),
        DemoChoice c => c.Options.Count > 5 ? Select(c) : Segmented(c),
        DemoAction a => Action(a, inMenu),
        DemoText x => TextBox(x, inMenu),
        DemoSlider s => SliderControl(s),
        DemoLink l => LinkControl(l),
        _ => Span(control.Label),
    };

    private static Content TitleOf(DemoControl c) => c.Title is { } t ? Attr("title", t) : Spread();

    private static Node FieldLabel(string text) => Span(Class("text-xs font-medium text-muted-foreground"), text);

    private static Node Toggle(DemoToggle t)
    {
        var on = new Signal<bool>(t.Get());
        _ = new Effect(() => on.Value = t.Get());
        return Label(Class("inline-flex h-8 cursor-pointer items-center gap-2 text-sm"), TitleOf(t),
            new BzSwitch
            {
                Checked = on,
                Size = SwitchSize.Sm,
                OnCheckedChange = v =>
                {
                    t.Set(v);
                    // A Set that changed nothing (or something else): show what is true.
                    on.Value = t.Get();
                },
                Attributes = [Attr("data-control", t.Key)],
            },
            t.Label);
    }

    private static Node Segmented(DemoChoice c)
    {
        var value = new Signal<string>(c.Get());
        _ = new Effect(() => value.Value = c.Get());
        return Div(Class("flex flex-col gap-1.5"), Attr("data-control", c.Key), TitleOf(c),
            FieldLabel(c.Label),
            new BzSegmentedControl
            {
                Value = value,
                Small = true,
                Label = c.Label,
                Options = [.. c.Options.Select(o => new Segment(o, o))],
                OnValueChange = v =>
                {
                    c.Set(v);
                    value.Value = c.Get();
                },
            });
    }

    private static Node Select(DemoChoice c)
    {
        var value = new Signal<string?>(c.Get());
        _ = new Effect(() => value.Value = c.Get());
        return Div(Class("flex flex-col gap-1.5"), Attr("data-control", c.Key), TitleOf(c),
            FieldLabel(c.Label),
            new BzSelect
            {
                Value = value,
                OnValueChange = v =>
                {
                    if (v is not null)
                    {
                        c.Set(v);
                    }
                },
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger { Size = SelectTriggerSize.Sm, AriaLabel = c.Label, Attributes = [Class("w-40")], ChildContent = new Slot(() => new BzSelectValue()) },
                    new BzSelectContent
                    {
                        ChildContent = new Slot(() => c.Options.Select(o => (Content)new BzSelectItem { Value = o, ChildContent = new Slot(() => o) }).ToArray()),
                    },
                }),
            });
    }

    private static Node Action(DemoAction a, bool inMenu) =>
        new BzButton
        {
            Variant = inMenu ? ButtonVariant.Ghost : ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            Disabled = a.Enabled is { } enabled ? new Prop<bool>(() => !enabled()) : default,
            OnClick = a.Run,
            Attributes =
            [
                Attr("data-control", a.Key),
                TitleOf(a),
                inMenu ? Attr("role", "menuitem") : Spread(),
                inMenu ? Class("w-full justify-start") : Spread(),
            ],
            ChildContent = new Slot(() => a.Label),
        }.Render();

    private static Node TextBox(DemoText x, bool inMenu)
    {
        var value = new Signal<string>(x.Get());
        return Label(Class(inMenu ? "flex flex-col gap-1 px-2 py-1" : "flex flex-col gap-1.5"), Attr("data-control", x.Key), TitleOf(x),
            FieldLabel(x.Label),
            new BzInputText
            {
                Value = value,
                Placeholder = x.Placeholder,
                OnValueChange = x.Set,
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter")
                    {
                        x.Submit?.Invoke();
                    }
                },
                Attributes = [Class(inMenu ? "h-8 w-full" : "h-8 w-48")],
            });
    }

    private static Node SliderControl(DemoSlider s)
    {
        var value = new Signal<double>(s.Get());
        _ = new Effect(() => value.Value = s.Get());
        return Div(Class("flex flex-col gap-1.5"), Attr("data-control", s.Key), TitleOf(s),
            Div(Class("flex items-baseline justify-between gap-3"),
                FieldLabel(s.Label),
                s.Text is { } text ? Span(Class("text-xs tabular-nums text-muted-foreground"), Text(text)) : Spread()),
            Div(Class("flex h-8 w-48 items-center"),
                new BzSlider
                {
                    Value = value,
                    Min = s.Min,
                    Max = s.Max,
                    Step = s.Step,
                    AriaLabel = s.Label,
                    OnValueChange = s.Set,
                    Attributes = [Class("w-full")],
                }));
    }

    private static Node LinkControl(DemoLink l) =>
        new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            RenderAs = new Slot<BzRenderProps>(p => A(Href(l.Href), Attr("target", "_blank"), Attr("rel", "noopener"),
                Attr("data-control", l.Key), TitleOf(l), Spread(p.Attributes), l.Label)),
        }.Render();
}
