// Port of Blaizio's BasePanelGroup, BasePanel, BaseResizeHandle and PanelInfo. The group's sizes are
// signals, so panels and handles follow them without a re-render. Pointer drag is ts/resizable.ts
// (it reports the movement as a % of the group); keys resize from C#.
// Left out: reading the document order back for a panel that appears after the first build
// (readPanelOrder needs a script result, which the bridge has no call for): a late panel is
// appended at the end, so put conditional panels last. Also the unnamed-handle console diagnostic.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

/// <summary>
/// A <see cref="BasePanel"/>'s registration in its group: its constraints (percentages of the group)
/// and its current size, which the group owns.
/// </summary>
public sealed class PanelInfo
{
    public string Id { get; init; } = "";

    /// <summary>The size the panel starts at, or <see langword="null"/> to share what is left equally.</summary>
    public double? DefaultSize { get; init; }

    public double MinSize { get; init; } = 10;

    public double MaxSize { get; init; } = 100;

    public bool Collapsible { get; init; }

    public double CollapsedSize { get; init; }

    internal Signal<double> SizeSignal { get; } = new(0);

    /// <summary>The current size, a percentage of the group (tracked).</summary>
    public double Size
    {
        get => SizeSignal.Value;
        internal set => SizeSignal.Value = value;
    }

    internal double PeekSize => SizeSignal.Peek();

    /// <summary>Whether the panel is collapsed (tracked).</summary>
    public bool IsCollapsed => Collapsible && Size <= CollapsedSize + 0.01;
}

/// <summary>
/// Headless resizable panel group: lays its panels out along <see cref="Orientation"/>, each taking
/// <c>flex-grow</c> = its size. A handle between two panels moves space from one to the other,
/// honouring each panel's min/max (and collapsing a collapsible panel dragged past its min).
/// </summary>
public sealed class BasePanelGroup : Component
{
    internal static readonly Context<BasePanelGroup?> Context = new("BlaizioNw.PanelGroup");

    private readonly List<PanelInfo> _panels = [];
    private readonly List<HandleSlot> _handles = [];
    // Bumped when membership changes, so a handle's bounds and value follow a neighbour change.
    private readonly Signal<int> _version = new(0);
    private double[] _snapshot = [];
    private bool _initialized;
    private readonly Signal<bool> _seeded = new(false);

    private sealed class HandleSlot
    {
        public PanelInfo? Before;
    }

    public Orientation Orientation { get; set; } = Orientation.Horizontal;

    /// <summary>Percentage points an arrow key resizes by. Defaults to 10.</summary>
    public double KeyboardStep { get; set; } = 10;

    /// <summary>Called with every panel's size whenever the layout changes (drag or keyboard).</summary>
    public Action<IReadOnlyList<double>>? OnLayout { get; set; }

    public Slot? ChildContent { get; set; }

    public bool IsHorizontal => Orientation == Orientation.Horizontal;

    /// <summary>Whether the sizes have been seeded (tracked; true once the group's first build has finished).</summary>
    public bool IsSeeded => _seeded.Value;

    /// <summary>The sizes, in panel order.</summary>
    public IReadOnlyList<double> Sizes => _panels.Select(p => p.PeekSize).ToArray();

    protected override Node Build()
    {
        Provide(Context, this);
        var root = Div(
            Attr("data-slot", "resizable-panel-group"),
            Attr("data-direction", IsHorizontal ? "horizontal" : "vertical"),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        // The children were built just now, in document order: seed their sizes.
        EnsureInitialized();
        return root;
    }

    internal void RegisterPanel(PanelInfo info)
    {
        _panels.Add(info);
        if (_initialized)
        {
            MakeRoomFor(info);
        }

        _version.Value++;
    }

    internal void UnregisterPanel(PanelInfo info)
    {
        var index = _panels.IndexOf(info);
        if (index < 0)
        {
            return;
        }

        _panels.RemoveAt(index);
        var previous = index > 0 ? _panels[index - 1] : null;
        foreach (var handle in _handles)
        {
            if (ReferenceEquals(handle.Before, info))
            {
                handle.Before = previous;
            }
        }

        _snapshot = [];
        _version.Value++;
        if (_initialized && _panels.Count > 0)
        {
            Normalize(_panels, 100);
            OnLayout?.Invoke(Sizes);
        }
    }

    internal int RegisterHandle()
    {
        _handles.Add(new HandleSlot { Before = _panels.Count > 0 ? _panels[^1] : null });
        _version.Value++;
        return _handles.Count - 1;
    }

    internal void UnregisterHandle(int index)
    {
        if (index >= 0 && index < _handles.Count)
        {
            _handles[index].Before = null;
            _version.Value++;
        }
    }

    private int PanelBefore(int handle) =>
        handle >= 0 && handle < _handles.Count && _handles[handle].Before is { } panel ? _panels.IndexOf(panel) : -1;

    /// <summary>The min/max of the panel before a handle (tracked).</summary>
    public (double Min, double Max) HandleBounds(int handle)
    {
        _ = _version.Value;
        var a = PanelBefore(handle);
        return a >= 0 ? (_panels[a].MinSize, _panels[a].MaxSize) : (0, 100);
    }

    /// <summary>The size of the panel before a handle (tracked).</summary>
    public double HandleValueNow(int handle)
    {
        _ = _version.Value;
        var a = PanelBefore(handle);
        return a >= 0 ? _panels[a].Size : 0;
    }

    private void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _seeded.Value = true;
        if (_panels.Count == 0)
        {
            return;
        }

        var explicitSum = _panels.Where(p => p.DefaultSize is not null).Sum(p => p.DefaultSize!.Value);
        var nullCount = _panels.Count(p => p.DefaultSize is null);
        var remaining = Math.Max(0, 100 - explicitSum);
        var sizes = _panels.Select(p => p.DefaultSize ?? (nullCount > 0 ? remaining / nullCount : 0)).ToArray();
        var total = sizes.Sum();
        for (var i = 0; i < _panels.Count; i++)
        {
            var p = _panels[i];
            var size = total > 0 ? sizes[i] / total * 100 : sizes[i];
            p.Size = Math.Clamp(size, p.Collapsible ? p.CollapsedSize : p.MinSize, p.MaxSize);
        }
    }

    // A late arrival takes its DefaultSize (or an equal share) and the others shrink to fit.
    private void MakeRoomFor(PanelInfo info)
    {
        var others = _panels.Where(p => !ReferenceEquals(p, info)).ToList();
        var wanted = info.DefaultSize ?? 100.0 / _panels.Count;
        info.Size = Math.Clamp(wanted, info.Collapsible ? info.CollapsedSize : info.MinSize, Math.Min(info.MaxSize, 100));
        Normalize(others, 100 - info.PeekSize);
        _snapshot = [];
        OnLayout?.Invoke(Sizes);
    }

    private static void Normalize(IReadOnlyList<PanelInfo> panels, double total)
    {
        if (panels.Count == 0)
        {
            return;
        }

        var sum = panels.Sum(p => p.PeekSize);
        foreach (var p in panels)
        {
            p.Size = sum > 0 ? p.PeekSize / sum * total : total / panels.Count;
        }
    }

    /// <summary>Snapshot the sizes a drag starts from.</summary>
    public void BeginResize() => _snapshot = _panels.Select(p => p.PeekSize).ToArray();

    /// <summary>Move <paramref name="totalDelta"/>% across the boundary at a handle, from the snapshot.</summary>
    public void DragResize(int handle, double totalDelta)
    {
        var a = PanelBefore(handle);
        var b = a + 1;
        if (a < 0 || b >= _panels.Count || _snapshot.Length != _panels.Count)
        {
            return;
        }

        var (pa, pb) = (_panels[a], _panels[b]);
        var pair = _snapshot[a] + _snapshot[b];
        var newA = ClampPanel(pa, _snapshot[a] + totalDelta);
        var newB = ClampPanel(pb, pair - newA);
        newA = pair - newB;
        pa.Size = newA;
        pb.Size = newB;
        OnLayout?.Invoke(Sizes);
    }

    /// <summary>End of a drag: report the final layout.</summary>
    public void EndResize() => OnLayout?.Invoke(Sizes);

    /// <summary>A one-shot keyboard resize at a handle.</summary>
    public void KeyResize(int handle, double delta)
    {
        BeginResize();
        DragResize(handle, delta);
    }

    // Snap a collapsible panel to collapsed-or-min when the target falls between them.
    internal static double ClampPanel(PanelInfo p, double value)
    {
        if (p.Collapsible)
        {
            if (value < p.MinSize)
            {
                value = value < (p.CollapsedSize + p.MinSize) / 2 ? p.CollapsedSize : p.MinSize;
            }

            return Math.Clamp(value, p.CollapsedSize, p.MaxSize);
        }

        return Math.Clamp(value, p.MinSize, p.MaxSize);
    }
}

/// <summary>
/// One resizable panel: registers with the enclosing group (in build order, which is document order)
/// and takes <c>flex: size 1 0px</c>. Constraints are percentages of the group.
/// </summary>
public sealed class BasePanel : Component
{
    public string? Id { get; set; }

    public double? DefaultSize { get; set; }

    public double MinSize { get; set; } = 10;

    public double MaxSize { get; set; } = 100;

    public bool Collapsible { get; set; }

    public double CollapsedSize { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(BasePanelGroup.Context);
        var info = new PanelInfo
        {
            Id = Id ?? Guid.NewGuid().ToString("n"),
            DefaultSize = DefaultSize,
            MinSize = MinSize,
            MaxSize = MaxSize,
            Collapsible = Collapsible,
            CollapsedSize = CollapsedSize,
        };
        if (group is not null)
        {
            group.RegisterPanel(info);
            OnCleanup(() => group.UnregisterPanel(info));
        }

        var declared = DefaultSize;
        string Flex()
        {
            // Not seeded (no group, or built before the group finished): lay out from the declaration.
            var seeded = group?.IsSeeded == true;
            var size = info.Size;
            var text = size.ToString("0.####", CultureInfo.InvariantCulture);
            var flex = seeded ? text + " 1 0px"
                : declared is { } d ? "0 1 " + d.ToString("0.####", CultureInfo.InvariantCulture) + "%"
                : "1 1 0px";
            return "flex:" + flex + ";overflow:hidden";
        }

        return Div(
            Attr("data-slot", "resizable-panel"),
            Id is null ? Spread() : Html.Id(Id),
            Attr("data-panel-size", () => ((int)Math.Round(info.Size)).ToString(CultureInfo.InvariantCulture)),
            Attr("data-collapsed", () => info.IsCollapsed ? "true" : null),
            Splat([Style(Flex), Splat(Attributes)]),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>
/// The draggable boundary between two panels: <c>role="separator"</c> with
/// <c>aria-valuemin/max/now</c> mirroring the panel before it. Arrows (on the group's axis), Home and
/// End resize from the keyboard.
/// </summary>
public sealed class BaseResizeHandle : Component
{
    /// <summary>Not focusable and no drag.</summary>
    public Prop<bool> Disabled { get; set; }

    /// <summary>What the handle resizes, e.g. "Resize sidebar".</summary>
    public string? AriaLabel { get; set; }

    public string? AriaLabelledBy { get; set; }

    /// <summary>Id of the primary panel this handle resizes.</summary>
    public string? AriaControls { get; set; }

    /// <summary>The cursor while dragging; defaults to the OS ew/ns-resize arrows.</summary>
    public string? DragCursor { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var group = Use(BasePanelGroup.Context);
        var index = group?.RegisterHandle() ?? -1;
        if (group is not null)
        {
            OnCleanup(() => group.UnregisterHandle(index));
        }

        var horizontal = group?.IsHorizontal ?? true;
        var disabled = Disabled;
        static string Round(double v) => ((int)Math.Round(v)).ToString(CultureInfo.InvariantCulture);

        void OnKey(DomEvent e)
        {
            if (disabled.Value || group is null)
            {
                return;
            }

            var step = group.KeyboardStep;
            var delta = e.Key switch
            {
                "ArrowLeft" when horizontal => -step,
                "ArrowRight" when horizontal => step,
                "ArrowUp" when !horizontal => -step,
                "ArrowDown" when !horizontal => step,
                "Home" => -100,
                "End" => 100,
                _ => 0,
            };
            if (delta != 0)
            {
                group.KeyResize(index, delta);
            }
        }

        var scripts = BzScripts.Current;
        BzScripts.Preload(["resizable"]);
        var handle = Div(
            Attr("data-slot", "resizable-handle"),
            Attr("role", "separator"),
            Attr("tabindex", () => disabled.Value ? "-1" : "0"),
            Attr("aria-orientation", horizontal ? "vertical" : "horizontal"),
            Attr("aria-valuemin", () => Round(group?.HandleBounds(index).Min ?? 0)),
            Attr("aria-valuemax", () => Round(group?.HandleBounds(index).Max ?? 100)),
            Attr("aria-valuenow", () => Round(group?.HandleValueNow(index) ?? 0)),
            AriaLabel is null ? Spread() : Attr("aria-label", AriaLabel),
            AriaLabelledBy is null ? Spread() : Attr("aria-labelledby", AriaLabelledBy),
            AriaControls is null ? Spread() : Attr("aria-controls", AriaControls),
            Attr("data-disabled", () => disabled.Value ? "true" : null),
            OnKeyDown(OnKey),
            Splat(Attributes),
            ChildContent is null ? Spread() : ChildContent);

        IBzScriptHandle? script = null;
        var cursor = DragCursor;
        // Wired whether or not it starts disabled: the script reads data-disabled on every press.
        OnMount(() => script = scripts.Create("resizable", "createResizeHandle", new BzArgs()
            .Element(handle)
            .Ref(new BzCallbacks((method, args) =>
            {
                switch (method)
                {
                    case "OnDragStart":
                        group?.BeginResize();
                        break;
                    case "OnDrag":
                        group?.DragResize(index, args[0].AsNumber());
                        break;
                    case "OnDragEnd":
                        group?.EndResize();
                        break;
                }
            }))
            .Bool(horizontal)
            .String(cursor)));
        OnCleanup(() => script?.Dispose());
        return handle;
    }
}
