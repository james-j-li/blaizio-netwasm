// Port of Blaizio.Base/Components/Toast: the store, the imperative service and the headless host over
// ts/toast.ts. Left out: BlaizioOptions (app-wide defaults; here bottom-right, 3 visible, 4 s, no close
// button, no rich colours, overridable on the provider) and ThemeService priming. Changed: content
// that upstream takes as a RenderFragment is a Slot; the store and service are taken from the
// services when registered (ToastServices.AddToasts), else one pair is shared by the app.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw;

public enum ToastType { Normal, Success, Info, Warning, Error, Loading }

/// <summary>Where a toast stack sits on the viewport. A toast can override the provider's, opening a second stack.</summary>
public enum ToastPosition { TopLeft, TopCenter, TopRight, BottomLeft, BottomCenter, BottomRight }

public static class ToastPositionExtensions
{
    /// <summary>The <c>data-y-position</c>: <c>top</c> or <c>bottom</c>.</summary>
    public static string Y(this ToastPosition position) => position switch
    {
        ToastPosition.TopLeft or ToastPosition.TopCenter or ToastPosition.TopRight => "top",
        _ => "bottom",
    };

    /// <summary>The <c>data-x-position</c>: <c>left</c>, <c>center</c> or <c>right</c>.</summary>
    public static string X(this ToastPosition position) => position switch
    {
        ToastPosition.TopLeft or ToastPosition.BottomLeft => "left",
        ToastPosition.TopCenter or ToastPosition.BottomCenter => "center",
        _ => "right",
    };
}

/// <summary>A button inside a toast: runs <see cref="OnClick"/>, then dismisses the toast.</summary>
public sealed record ToastAction(string Label, Action OnClick);

/// <summary>The content and behaviour of one toast. Immutable; build a changed copy with <c>with</c>.</summary>
public sealed record ToastData
{
    public ToastType Type { get; init; } = ToastType.Normal;

    public string? Title { get; init; }

    /// <summary>Custom headline content, overriding <see cref="Title"/>.</summary>
    public Slot? TitleContent { get; init; }

    public string? Description { get; init; }

    public Slot? DescriptionContent { get; init; }

    /// <summary>How long before it closes by itself. Unset: the provider's default.</summary>
    public TimeSpan? Duration { get; init; }

    public ToastAction? Action { get; init; }

    public ToastAction? Cancel { get; init; }

    /// <summary>Show the close button. Unset: the provider's default.</summary>
    public bool? CloseButton { get; init; }

    /// <summary>The user can dismiss it (swipe, close button). Defaults to <see langword="true"/>.</summary>
    public bool Dismissible { get; init; } = true;

    /// <summary>Fill it with its type's colour. Unset: the provider's default.</summary>
    public bool? RichColors { get; init; }

    /// <summary>Its own corner instead of the provider's.</summary>
    public ToastPosition? Position { get; init; }

    /// <summary>Its own reading direction.</summary>
    public Direction? Direction { get; init; }

    /// <summary>A custom icon, overriding the type's.</summary>
    public Slot? Icon { get; init; }

    public bool ShowIcon { get; init; } = true;

    /// <summary>Called when the user dismisses it.</summary>
    public Action? OnDismiss { get; init; }

    /// <summary>Called when it closes by itself.</summary>
    public Action? OnAutoClose { get; init; }

    /// <summary>Stays until dismissed (no timer).</summary>
    public bool Persistent { get; init; }
}

/// <summary>Per-toast options for the <see cref="IToastService"/> methods.</summary>
public record ToastOptions
{
    /// <summary>An existing toast's id updates that toast in place.</summary>
    public string? Id { get; init; }

    public string? Description { get; init; }

    public Slot? DescriptionContent { get; init; }

    public TimeSpan? Duration { get; init; }

    public ToastAction? Action { get; init; }

    public ToastAction? Cancel { get; init; }

    public bool? CloseButton { get; init; }

    public bool Dismissible { get; init; } = true;

    public bool? RichColors { get; init; }

    public ToastPosition? Position { get; init; }

    public Direction? Direction { get; init; }

    public Slot? Icon { get; init; }

    public bool ShowIcon { get; init; } = true;

    public bool Persistent { get; init; }

    public Action? OnDismiss { get; init; }

    public Action? OnAutoClose { get; init; }
}

/// <summary>What <see cref="IToastService.Track{T}"/> shows while an operation runs and after it ends.</summary>
public sealed record ToastTrackOptions<T>
{
    public string Loading { get; init; } = "Loading…";

    public Func<T, string>? Success { get; init; }

    public Func<Exception, string>? Error { get; init; }

    public ToastPosition? Position { get; init; }
}

/// <summary>A live toast: a stable id and its current data, as signals the host renders.</summary>
public sealed class ToastInstance
{
    internal ToastInstance(string id, ToastData data)
    {
        Id = id;
        Data = new Signal<ToastData>(data);
    }

    public string Id { get; }

    public Signal<ToastData> Data { get; }

    /// <summary>How many times the data was replaced: the engine gives updated content its full time.</summary>
    public Signal<int> Revision { get; } = new(0);

    /// <summary>Something asked to dismiss it: the engine plays the exit, then reports it removed.</summary>
    public Signal<bool> DismissRequested { get; } = new(false);
}

/// <summary>The live toasts behind <see cref="IToastService"/>, oldest first.</summary>
public sealed class ToastStore
{
    private static readonly RenderLocal<ToastStore> SharedLocal = new(() => new ToastStore());

    /// <summary>The store used when none is registered in the services: one per app, one per render on a server.</summary>
    public static ToastStore Shared => SharedLocal.Value;

    private readonly List<ToastInstance> _instances = new();
    private int _nextId;

    /// <summary>Changes whenever a toast is added, updated, dismissed or removed (tracked).</summary>
    public Signal<int> Version { get; } = new(0);

    public IReadOnlyList<ToastInstance> Toasts => _instances;

    /// <summary>Shows a toast, or replaces the data of the toast with <paramref name="id"/>. Returns its id.</summary>
    public string Show(ToastData data, string? id = null)
    {
        if (data is null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        id ??= "bz-toast-" + (++_nextId).ToString(CultureInfo.InvariantCulture);
        Scheduler.Batch(() =>
        {
            if (Find(id) is { } existing)
            {
                existing.Data.Value = data;
                existing.Revision.Value++;
                existing.DismissRequested.Value = false;
            }
            else
            {
                _instances.Add(new ToastInstance(id, data));
            }

            Version.Value++;
        });
        return id;
    }

    /// <summary>Replaces an existing toast's data in place. No-op if it is gone.</summary>
    public void Update(string id, ToastData data)
    {
        if (Find(id) is not { } instance)
        {
            return;
        }

        Scheduler.Batch(() =>
        {
            instance.Data.Value = data;
            instance.Revision.Value++;
            Version.Value++;
        });
    }

    /// <summary>Dismisses the toast with <paramref name="id"/>, or all of them. The exit animation plays first.</summary>
    public void Dismiss(string? id = null)
    {
        Scheduler.Batch(() =>
        {
            foreach (var instance in _instances)
            {
                if (id is null || instance.Id == id)
                {
                    instance.DismissRequested.Value = true;
                }
            }

            Version.Value++;
        });
    }

    /// <summary>The engine has animated a toast out: calls its callback and drops it.</summary>
    public void NotifyRemoved(string id, bool autoClose)
    {
        if (Find(id) is not { } instance)
        {
            return;
        }

        try
        {
            var data = instance.Data.Peek();
            (autoClose ? data.OnAutoClose : data.OnDismiss)?.Invoke();
        }
        finally
        {
            _instances.Remove(instance);
            Version.Value++;
        }
    }

    private ToastInstance? Find(string id) => _instances.Find(t => t.Id == id);
}

/// <summary>
/// Raise notifications from anywhere. Needs one toast provider on the page. Every method returns the
/// toast's id, for <see cref="ToastOptions.Id"/> (update it) or <see cref="Dismiss"/>.
/// </summary>
public interface IToastService
{
    string Show(string title, ToastOptions? options = null);

    /// <summary>A toast whose body is your own content.</summary>
    string Show(Slot content, ToastOptions? options = null);

    string Message(string title, ToastOptions? options = null);

    string Success(string title, ToastOptions? options = null);

    string Info(string title, ToastOptions? options = null);

    string Warning(string title, ToastOptions? options = null);

    string Error(string title, ToastOptions? options = null);

    /// <summary>A toast with a spinner that stays until it is dismissed or updated.</summary>
    string Loading(string title, ToastOptions? options = null);

    /// <summary>One toast for an operation: loading while it runs, then success or error in place. Never throws.</summary>
    Task Track<T>(Func<Task<T>> operation, ToastTrackOptions<T> options);

    void Dismiss(string? id = null);
}

/// <inheritdoc cref="IToastService"/>
public sealed class ToastService : IToastService
{
    /// <summary>The service used when none is registered, over <see cref="ToastStore.Shared"/>.</summary>
    public static ToastService Shared => SharedLocal.Value;

    private static readonly RenderLocal<ToastService> SharedLocal = new(() => new ToastService(ToastStore.Shared));

    private readonly ToastStore _store;

    public ToastService(ToastStore store) => _store = store;

    /// <summary>The registered service, or <see cref="Shared"/>. Call while building.</summary>
    public static IToastService Current => TryInject<IToastService>(out var s) ? s : Shared;

    public string Show(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Normal, options), options?.Id);

    public string Show(Slot content, ToastOptions? options = null) => _store.Show(Build(null, content, ToastType.Normal, options), options?.Id);

    public string Message(string title, ToastOptions? options = null) => Show(title, options);

    public string Success(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Success, options), options?.Id);

    public string Info(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Info, options), options?.Id);

    public string Warning(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Warning, options), options?.Id);

    public string Error(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Error, options), options?.Id);

    public string Loading(string title, ToastOptions? options = null) => _store.Show(Build(title, null, ToastType.Loading, options), options?.Id);

    public async Task Track<T>(Func<Task<T>> operation, ToastTrackOptions<T> options)
    {
        var position = new ToastOptions { Position = options.Position };
        var id = _store.Show(Build(options.Loading, null, ToastType.Loading, position));
        try
        {
            var result = await operation();
            _store.Show(Build(options.Success?.Invoke(result) ?? "Success", null, ToastType.Success, position), id);
        }
        catch (Exception ex)
        {
            _store.Show(Build(options.Error?.Invoke(ex) ?? "Something went wrong", null, ToastType.Error, position), id);
        }
    }

    public void Dismiss(string? id = null) => _store.Dismiss(id);

    private static ToastData Build(string? title, Slot? content, ToastType type, ToastOptions? o) => new()
    {
        Type = type,
        Title = title,
        TitleContent = content,
        Description = o?.Description,
        DescriptionContent = o?.DescriptionContent,
        Duration = o?.Duration,
        Action = o?.Action,
        Cancel = o?.Cancel,
        CloseButton = o?.CloseButton,
        Dismissible = o?.Dismissible ?? true,
        RichColors = o?.RichColors,
        Position = o?.Position,
        Direction = o?.Direction,
        Icon = o?.Icon,
        ShowIcon = o?.ShowIcon ?? true,
        Persistent = o?.Persistent ?? false,
        OnDismiss = o?.OnDismiss,
        OnAutoClose = o?.OnAutoClose,
    };
}

public static class ToastServices
{
    /// <summary>Registers a <see cref="ToastStore"/> and an <see cref="IToastService"/> over it.</summary>
    public static Services AddToasts(this Services services)
    {
        var store = new ToastStore();
        return services.Add(store).Add<IToastService>(new ToastService(store));
    }
}

/// <summary>What the host's template gets for each toast: the instance, and the close-button and colour flags resolved against the provider's defaults.</summary>
public sealed record ToastRenderContext(ToastInstance Instance, ToastData Data, bool CloseButton, bool RichColors);

/// <summary>
/// The headless toast host: an <c>aria-live</c> <c>section</c> with one fixed <c>ol</c> per occupied
/// corner and an <c>li data-bz-toast</c> per toast, carrying the static data contract. Everything that
/// moves (stacking, enter and exit, hover to expand, swipe to dismiss, the timers) is ts/toast.ts,
/// which this host tells to <c>sync()</c> after every change and which reports when a toast has
/// finished leaving - the only way one is dropped.
/// </summary>
public sealed class BaseToastProvider : Component
{
    public ToastPosition Position { get; set; } = ToastPosition.BottomRight;

    public int VisibleToasts { get; set; } = 3;

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4);

    public bool CloseButton { get; set; }

    public bool RichColors { get; set; }

    public string AriaLabel { get; set; } = "Notifications";

    /// <summary>Classes for each <c>ol</c> stack.</summary>
    public string? ListClass { get; set; }

    /// <summary>Classes for each <c>li</c> toast.</summary>
    public string? ToastClass { get; set; }

    /// <summary>The inside of each toast. Rebuilt when the toast's data is replaced.</summary>
    public Slot<ToastRenderContext>? ChildContent { get; set; }

    protected override Node Build()
    {
        var store = TryInject<ToastStore>(out var s) ? s : ToastStore.Shared;
        var scripts = BzScripts.Current;
        var dir = BaseDirectionProvider.Current ?? Direction.Ltr;
        var (defaultPosition, visible, duration, closeButton, richColors) = (Position, VisibleToasts, Duration, CloseButton, RichColors);
        var (listClass, toastClass, child) = (ListClass, ToastClass, ChildContent);

        ToastPosition PositionOf(ToastInstance t) => t.Data.Value.Position ?? defaultPosition;

        IReadOnlyList<ToastPosition> Positions()
        {
            _ = store.Version.Value;
            return store.Toasts.Select(PositionOf).Distinct().OrderByDescending(p => p == defaultPosition).ToList();
        }

        // Newest first within a corner: child 0 is the front toast, as the engine lays them out.
        IReadOnlyList<ToastInstance> At(ToastPosition position)
        {
            _ = store.Version.Value;
            var list = store.Toasts.Where(t => PositionOf(t) == position).ToList();
            list.Reverse();
            return list;
        }

        string DurationOf(ToastData data)
        {
            var persistent = data.Persistent
                || (data.Type == ToastType.Loading && data.Duration is null)
                || data.Duration == TimeSpan.MaxValue;
            return persistent
                ? "infinity"
                : ((int)(data.Duration ?? duration).TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
        }

        Node Toast(ToastPosition position, ToastInstance instance) => Li(
            toastClass is null ? Spread() : Class(toastClass),
            Attr("data-bz-toast", ""),
            Attr("data-bz-toast-id", instance.Id),
            Attr("data-bz-toast-type", () => TypeAttribute(instance.Data.Value.Type)),
            Attr("data-bz-toast-duration", () => DurationOf(instance.Data.Value)),
            Attr("data-bz-toast-revision", () => instance.Revision.Value > 0 ? instance.Revision.Value.ToString(CultureInfo.InvariantCulture) : null),
            Attr("data-y-position", position.Y()),
            Attr("data-x-position", position.X()),
            Attr("data-dismissible", () => instance.Data.Value.Dismissible ? "true" : "false"),
            Attr("data-styled", "true"),
            Attr("data-rich-colors", () => (instance.Data.Value.RichColors ?? richColors) ? "true" : "false"),
            Attr("data-bz-toast-dismiss", () => instance.DismissRequested.Value ? "true" : null),
            Attr("dir", () => instance.Data.Value.Direction?.ToAttribute()),
            Attr("tabindex", "0"),
            child is null
                ? Spread()
                : Each(() => new[] { instance.Revision.Value }, r => r, _ =>
                {
                    var data = instance.Data.Peek();
                    var close = (data.CloseButton ?? closeButton) && data.Type != ToastType.Loading;
                    return Contents.Of([], new Slot(() => child.With(new ToastRenderContext(instance, data, close, data.RichColors ?? richColors))));
                }));

        IBzScriptHandle? engine = null;
        Element root = null!;
        root = El("section",
            Attr("data-bz-toaster-root", ""),
            Attr("aria-label", AriaLabel),
            Attr("tabindex", "-1"),
            Attr("aria-live", "polite"),
            Attr("aria-relevant", "additions text"),
            Attr("aria-atomic", "false"),
            Splat(Attributes),
            Each(Positions, p => p, position => Ol(
                listClass is null ? Spread() : Class(listClass),
                Attr("data-bz-toaster", ""),
                Attr("dir", dir.ToAttribute()),
                Attr("data-y-position", position.Y()),
                Attr("data-x-position", position.X()),
                Attr("data-bz-visible-toasts", visible.ToString(CultureInfo.InvariantCulture)),
                Each(() => At(position), t => t.Id, t => Toast(position, t)))));

        OnMount(() => engine = scripts.Create("toast", "createToaster", new BzArgs()
            .Element(root)
            .Ref(new BzCallbacks((method, args) =>
            {
                if (method == "Remove")
                {
                    store.NotifyRemoved(args[0].AsString() ?? "", args[1].AsBool());
                }
            }))));
        OnCleanup(() => engine?.Dispose());

        // Every change: once the DOM has it, the engine reconciles (enter, exit, new content, timers).
        _ = new Effect(() =>
        {
            _ = store.Version.Value;
            OnMount(() => engine?.Invoke("sync"));
        });
        return root;
    }

    private static string TypeAttribute(ToastType type) => type switch
    {
        ToastType.Success => "success",
        ToastType.Info => "info",
        ToastType.Warning => "warning",
        ToastType.Error => "error",
        ToastType.Loading => "loading",
        _ => "normal",
    };
}
