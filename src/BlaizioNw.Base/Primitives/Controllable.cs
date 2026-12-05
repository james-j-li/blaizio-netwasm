using System;
using System.Collections.Generic;
using NetWasm.UI.Reactive;

namespace BlaizioNw;

/// <summary>
/// Controlled and uncontrolled state, the NetWasm.UI way. Blaizio's components take
/// <c>Open</c> / <c>DefaultOpen</c> / <c>OpenChanged</c> and reconcile them on every render
/// (<c>ControllableState</c>). Here a component builds once, so the same three become:
/// <list type="bullet">
/// <item><description><c>Signal&lt;T&gt;? Open</c>: controlled, the caller owns it (<c>@bind-Open</c>);</description></item>
/// <item><description><c>T DefaultOpen</c>: uncontrolled, the component keeps its own signal, starting here;</description></item>
/// <item><description><c>Action&lt;T&gt;? OnOpenChange</c>: called when the <i>user</i> changes it, in both modes.</description></item>
/// </list>
/// That is the convention of NwUi.Primitives (docs/headless-libraries.md, "API conventions"), so
/// these components sit beside those without surprises.
/// </summary>
public sealed class Controllable<T>
{
    private readonly Action<T>? _onChange;

    public Controllable(Signal<T>? controlled, T defaultValue, Action<T>? onChange)
    {
        Signal = controlled ?? new Signal<T>(defaultValue);
        _onChange = onChange;
    }

    /// <summary>The state: the caller's signal, or the component's own.</summary>
    public Signal<T> Signal { get; }

    /// <summary>Reads the state (tracked).</summary>
    public T Value => Signal.Value;

    /// <summary>A user action changes the state. Writes it and tells the caller; a no-op when equal.</summary>
    public void Set(T value)
    {
        if (EqualityComparer<T>.Default.Equals(Signal.Peek(), value))
        {
            return;
        }

        Signal.Value = value;
        _onChange?.Invoke(value);
    }
}
