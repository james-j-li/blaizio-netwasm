using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class FieldTests
{
    [Fact]
    public void Label_control_description_and_error_are_wired_and_follow_validity()
    {
        var error = new Signal<string?>("Required");
        using var r = TestRenderer.Render(new BzField
        {
            Error = new Prop<string?>(() => error.Value),
            ChildContent = new Slot(() => new Content[]
            {
                new BzFieldLabel { ChildContent = new Slot(() => "Email") },
                new BzFieldControl { ChildContent = new Slot<BzRenderProps>(p => Input(Spread(p.Attributes))) },
                new BzFieldDescription { ChildContent = new Slot(() => "Help") },
                new BzFieldError(),
            }),
        });
        var input = r.Find("input");
        Assert.Equal(input.GetAttribute("id"), r.Find("label").GetAttribute("for"));
        Assert.Equal("true", r.Find("[data-slot=field]").GetAttribute("data-invalid"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        var ids = input.GetAttribute("aria-describedby")!.Split(' ');
        Assert.Equal("Help", r.Find("#" + ids[0]).Text);
        Assert.Equal("Required", r.Find("#" + ids[1]).Text);
        Assert.Equal("alert", r.Find("#" + ids[1]).GetAttribute("role"));

        error.Value = null;
        Assert.Null(r.Find("[data-slot=field]").GetAttribute("data-invalid"));
        Assert.Null(input.GetAttribute("aria-invalid"));
        Assert.Equal(ids[0], input.GetAttribute("aria-describedby"));
        Assert.Empty(r.FindAll("[data-slot=field-error]"));
    }
}
