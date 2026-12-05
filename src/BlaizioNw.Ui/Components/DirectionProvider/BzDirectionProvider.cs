using NetWasm.UI;

namespace BlaizioNw.Ui;

/// <summary>
/// Gives every Blaizio component beneath it a reading direction: a thin pass-through to
/// <see cref="BaseDirectionProvider"/>. Pair it with <c>dir="rtl"</c> on a document ancestor
/// (<c>&lt;html dir="rtl"&gt;</c>) so the CSS logical properties mirror in step; this drives the
/// direction-aware behaviour (arrow keys), <c>dir</c> drives the layout.
/// </summary>
public sealed class BzDirectionProvider : Component
{
    public Direction Dir { get; set; } = Direction.Ltr;

    public Slot? ChildContent { get; set; }

    protected override Node Build() =>
        new BaseDirectionProvider { Dir = Dir, ChildContent = ChildContent, Attributes = Attributes }.Render();
}
