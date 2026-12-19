using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using Scheduling.Sources;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace BlaizioNw.Scheduler;

/// <summary>
/// What the sources part shows and how it saves: the sources' names, and the host's save. Make it first and pass
/// <see cref="Hook"/>'s options to the loader, so that a source that fails to load can say so in a toast:
/// <code>
/// var sources = new SchedulerSourcesOptions { Names = { ["jobs"] = "Jobs" }, OnSave = SaveAsync, SaveSourceId = "jobs" };
/// var loader = new SourceLoader(schedule, sources.Hook(new SourceLoaderOptions { End = end }));
/// chrome.UseSources(loader, sources);
/// </code>
/// </summary>
public sealed class SchedulerSourcesOptions
{
    private readonly List<SourceFailedArgs> _early = [];
    private Action<SourceFailedArgs>? _failed;
    private Action<SourceLoadedArgs>? _loaded;

    /// <summary>The name each source shows (by its id); a source without one shows its id.</summary>
    public Dictionary<string, string> Names { get; init; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Save: sends the changes (<see cref="SourceLoader.Changes"/>) to the host's store, and gives back the keys the store
    /// gave the new events (by event id; null: none), or throws to say it failed (the message is shown). Null: no Save button.
    /// </summary>
    public Func<SourceChanges, Task<Func<int, string?>?>>? OnSave { get; init; }

    /// <summary>The source that new events join once saved (<see cref="SourceLoader.MarkSaved"/>); null: none.</summary>
    public string? SaveSourceId { get; init; }

    /// <summary>A toast when a source fails to load, with the reason and Retry (default on).</summary>
    public bool FailureToasts { get; init; } = true;

    /// <summary>
    /// <paramref name="options"/> (or the defaults) with <see cref="SourceLoaderOptions.OnSourceFailed"/> and
    /// <see cref="SourceLoaderOptions.OnSourceLoaded"/> also telling the part; the hooks already set still run, first.
    /// </summary>
    public SourceLoaderOptions Hook(SourceLoaderOptions? options = null)
    {
        var o = options ?? new SourceLoaderOptions();
        var failed = o.OnSourceFailed;
        var loaded = o.OnSourceLoaded;
        return new SourceLoaderOptions
        {
            Margin = o.Margin,
            MaxEvents = o.MaxEvents,
            Start = o.Start,
            End = o.End,
            FrameBudget = o.FrameBudget,
            Shimmer = o.Shimmer,
            OnLoading = o.OnLoading,
            ResourceOf = o.ResourceOf,
            Series = o.Series,
            OnSourceLoaded = a =>
            {
                loaded?.Invoke(a);
                _loaded?.Invoke(a);
            },
            OnSourceFailed = a =>
            {
                failed?.Invoke(a);
                if (_failed is { } tell)
                {
                    tell(a);
                }
                else
                {
                    _early.Add(a);
                }
            },
        };
    }

    internal void Listen(Action<SourceFailedArgs> failed, Action<SourceLoadedArgs> loaded)
    {
        _failed = failed;
        _loaded = loaded;
        foreach (var a in _early)
        {
            failed(a);
        }

        _early.Clear();
    }

    internal string NameOf(string id) => Names.TryGetValue(id, out var name) ? name : id;
}

/// <summary>Where Save is: nothing happening, saving, just saved, or failed (with the reason).</summary>
public enum SchedulerSaveState
{
    Idle,
    Saving,
    Saved,
    Failed,
}

/// <summary>
/// The sources part (<see cref="SchedulerSourcesExtensions.UseSources"/>): a Sources button in the toolbar opening a popover
/// (a sheet from More on a phone) that lists the loader's sources, each with its colour, a switch, Load again and the count
/// it holds; a thin line under the toolbar while anything loads; a toast when a source fails, with Retry; and, with
/// <see cref="SchedulerSourcesOptions.OnSave"/>, a Save button with the count of unsaved changes.
/// </summary>
public sealed class BzSchedulerSources : SchedulerChromePart
{
    private readonly SourceLoader _loader;
    private readonly SchedulerSourcesOptions _options;
    private readonly Signal<bool> _sheet = new(false);
    private readonly Signal<int> _failures = new(0);
    private readonly Dictionary<string, SourceFailedArgs> _failed = new(StringComparer.Ordinal);
    private readonly Signal<int> _pending = new(0);
    private readonly Dictionary<string, Signal<bool>> _enabled = new(StringComparer.Ordinal);
    private bool _counting;

    public BzSchedulerSources(SourceLoader loader, SchedulerSourcesOptions? options = null)
    {
        _loader = loader;
        _options = options ?? new SchedulerSourcesOptions();
        _options.Listen(Failed, Loaded);
    }

    /// <summary>The loader it shows.</summary>
    public SourceLoader Loader => _loader;

    /// <summary>How many changes Save would send (new, changed and removed events).</summary>
    public Signal<int> Pending => _pending;

    /// <summary>Where Save is.</summary>
    public Signal<SchedulerSaveState> SaveState { get; } = new(SchedulerSaveState.Idle);

    /// <summary>Why the last Save failed (while <see cref="SaveState"/> is Failed).</summary>
    public Signal<string> SaveError { get; } = new("");

    /// <summary>The sources that failed to load and have not loaded since, by id.</summary>
    public IReadOnlyCollection<string> FailedSources
    {
        get
        {
            _ = _failures.Value;
            return _failed.Keys;
        }
    }

    public override SchedulerToolbarItem? ToolbarItem(TimelineModel m)
    {
        Count(m);
        return new SchedulerToolbarItem(Div(
            Class("bz-scheduler-contents"),
            Div(Class("bz-scheduler-wide-only"), SourcesPopover(m)),
            _options.OnSave is null ? Spread() : SaveButton(m)));
    }

    public override SchedulerMoreItem? MoreItem(TimelineModel m) => new(
        "more-sources",
        () => m.T(ChromeText.Sources),
        () => m.F(ChromeText.HeldCount, Thousands(_loader.Held.Value)),
        SchedulerIcons.Database,
        () => _sheet.Value = true);

    public override Node? UnderToolbar(TimelineModel m) => Div(
        Class("bz-scheduler-loading"),
        Attr("data-scheduler", "loading"),
        Attr("role", "progressbar"),
        Attr("aria-label", () => m.T(ChromeText.Loading)),
        Attr("hidden", () => _loader.IsLoading.Value ? null : ""),
        Div(Class("bz-scheduler-loading-bar")));

    public override Node? Overlay(TimelineModel m) => new BzSchedulerSheet
    {
        Open = _sheet,
        Part = "sources-panel",
        Model = m,
        Attributes = [Class("bz-scheduler-sources-sheet")],
        Title = new Slot(() => Text(() => m.T(ChromeText.SourcesTitle))),
        ChildContent = new Slot(() => Body(m, "sheet")),
    }.Render();

    /// <summary>Saves now (what the Save button does).</summary>
    public async Task Save()
    {
        var m = Chrome.Model;
        if (_options.OnSave is not { } save || SaveState.Peek() == SchedulerSaveState.Saving)
        {
            return;
        }

        var changes = _loader.Changes();
        if (changes.IsEmpty)
        {
            SaveState.Value = SchedulerSaveState.Idle;
            return;
        }

        SaveState.Value = SchedulerSaveState.Saving;
        try
        {
            var keys = await save(changes);
            _loader.MarkSaved(_options.SaveSourceId, keys);
            SaveError.Value = "";
            SaveState.Value = SchedulerSaveState.Saved;
            Recount();
            Timers.After(2500, () =>
            {
                if (SaveState.Peek() == SchedulerSaveState.Saved)
                {
                    SaveState.Value = SchedulerSaveState.Idle;
                }
            });
        }
        catch (Exception ex)
        {
            SaveError.Value = ex.Message;
            SaveState.Value = SchedulerSaveState.Failed;
            if (m is not null && Chrome.ToastsOrNull is { } toasts)
            {
                toasts.Error(m.F(ChromeText.SaveFailed, ex.Message), new ToastOptions
                {
                    Id = "bz-scheduler-save-failed",
                    Duration = TimeSpan.FromSeconds(10),
                    RichColors = true,
                    Action = new ToastAction(m.T(ChromeText.Retry), () => _ = Save()),
                });
            }
        }
    }

    // ---- the count of unsaved changes ---------------------------------------------------------------

    private void Count(TimelineModel m)
    {
        if (_options.OnSave is null)
        {
            return;
        }

        // Every edit moves the revision; the count is taken a moment later, once per burst of edits.
        _ = new Effect(() =>
        {
            _ = m.Revision.Value;
            _ = _loader.Held.Value;
            if (_counting)
            {
                return;
            }

            _counting = true;
            Timers.After(120, () =>
            {
                _counting = false;
                Recount();
            });
        });
    }

    private void Recount()
    {
        var c = _loader.Changes();
        var n = c.Added.Count + c.Updated.Count + c.Removed.Count;
        if (_pending.Peek() != n)
        {
            _pending.Value = n;
        }

        if (n > 0 && SaveState.Peek() == SchedulerSaveState.Saved)
        {
            SaveState.Value = SchedulerSaveState.Idle;
        }
    }

    // ---- loads that failed ------------------------------------------------------------------------

    private void Failed(SourceFailedArgs a)
    {
        _failed[a.SourceId] = a;
        _failures.Value = _failures.Peek() + 1;
        var m = Chrome?.Model;
        if (!_options.FailureToasts || m is null || Chrome!.ToastsOrNull is not { } toasts)
        {
            return;
        }

        var name = _options.NameOf(a.SourceId);
        Timers.After(1, () => toasts.Error(m.F(ChromeText.SourceFailed, name), new ToastOptions
        {
            // One toast per source: a second failure replaces the first.
            Id = "bz-scheduler-source-" + a.SourceId,
            Description = Reason(a.Error),
            Duration = TimeSpan.FromSeconds(12),
            RichColors = true,
            Action = new ToastAction(m.T(ChromeText.Retry), () => Retry(a.SourceId)),
        }));
    }

    // A stretch that failed has loaded since (a Retry, or Load again): the failure is over.
    private void Loaded(SourceLoadedArgs a)
    {
        var id = a.SourceId;
        if (_failed.TryGetValue(id, out var f) && f.Range.Start < a.Range.End && a.Range.Start < f.Range.End && _failed.Remove(id))
        {
            _failures.Value = _failures.Peek() + 1;
            Chrome?.ToastsOrNull?.Dismiss("bz-scheduler-source-" + id);
        }
    }

    private void Retry(string id)
    {
        if (_failed.TryGetValue(id, out var a))
        {
            _failed.Remove(id);
            _failures.Value = _failures.Peek() + 1;
            a.Retry();
        }
        else
        {
            _loader.Refetch(id);
        }
    }

    private static string Reason(Exception e) => e is AggregateException { InnerException: { } inner } ? inner.Message : e.Message;

    // ---- the surfaces -----------------------------------------------------------------------------

    private Node SourcesPopover(TimelineModel m) => new BzPopover
    {
        ChildContent = new Slot(() => new Content[]
        {
            new BzPopoverTrigger
            {
                Variant = ButtonVariant.Outline,
                Size = ButtonSize.Sm,
                Attributes = [Attr("data-scheduler", "sources")],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzIcon { Icon = SchedulerIcons.Database },
                    Text(() => m.T(ChromeText.Sources)),
                    // A dot while one of them failed to load.
                    Span(Class("bz-scheduler-alert-dot"), Attr("hidden", () => FailedSources.Count > 0 ? null : ""), Attr("aria-hidden", "true")),
                }),
            },
            new BzPopoverContent
            {
                Align = Align.End,
                Attributes = [Class("bz-scheduler-sources"), Attr("data-scheduler", "sources-panel"), m.Dir(), m.Lang()],
                ChildContent = new Slot(() => new Content[]
                {
                    new BzPopoverHeader
                    {
                        ChildContent = new Slot(() => new BzPopoverTitle { ChildContent = new Slot(() => Text(() => m.T(ChromeText.SourcesTitle))) }),
                    },
                    Body(m, "popover"),
                }),
            },
        }),
    }.Render();

    // Whether a source is on, as one signal per source: the popover's and the sheet's switches (and the
    // statuses) all read it, so turning a source off in one shows in the other.
    private Signal<bool> Enabled(string id)
    {
        if (!_enabled.TryGetValue(id, out var on))
        {
            on = new Signal<bool>(_loader.IsEnabled(id));
            _enabled[id] = on;
        }

        return on;
    }

    // The app may call SourceLoader.SetEnabled itself: turning a source on or off loads or drops events,
    // so the switches look at the loader again whenever its loading state or count moves.
    private void FollowLoader()
    {
        _ = _loader.IsLoading.Value;
        _ = _loader.Held.Value;
        NetWasm.UI.Reactive.Scheduler.Batch(() =>
        {
            foreach (var (id, on) in _enabled)
            {
                var now = _loader.IsEnabled(id);
                if (on.Peek() != now)
                {
                    on.Value = now;
                }
            }
        });
    }

    private Node Body(TimelineModel m, string where)
    {
        _ = new Effect(FollowLoader);
        var rows = _loader.Sources.Select(s => (Content)Row(m, s, where)).ToArray();
        return Div(
            Class("bz-scheduler-sources-body"),
            Ul([Class("bz-scheduler-source-list"), Attr("role", "list"), .. rows]),
            Div(
                Class("bz-scheduler-sources-foot"),
                Span(Class("bz-scheduler-hint"), Attr("data-scheduler", "held"), Attr("aria-live", "polite"), Text(() =>
                    m.F(ChromeText.HeldCount, Thousands(_loader.Held.Value)) + (_loader.IsLoading.Value ? " · " + m.T(ChromeText.Loading) : ""))),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    OnClick = () => SchedulerChromeKit.AfterKey(() =>
                    {
                        _failed.Clear();
                        _failures.Value = _failures.Peek() + 1;
                        _loader.Refetch();
                    }),
                    Attributes = [Attr("data-scheduler", "refetch-all")],
                    ChildContent = new Slot(() => new Content[] { new BzIcon { Icon = SchedulerIcons.Refresh }, Text(() => m.T(ChromeText.RefetchAll)) }),
                }));
    }

    private Node Row(TimelineModel m, IEventSource s, string where)
    {
        var id = s.Id;
        var name = _options.NameOf(id);
        var labelId = UseId("bz-scheduler-source-" + where);
        var on = Enabled(id);
        return Li(
            Class("bz-scheduler-source"),
            Attr("data-source", id),
            Span(Class("bz-scheduler-dot"), Attr("data-colour", s.Colour is { } c ? c.ToString(System.Globalization.CultureInfo.InvariantCulture) : "none"), Attr("aria-hidden", "true")),
            Div(
                Class("bz-scheduler-source-text"),
                Span(Id(labelId), Class("bz-scheduler-source-name"), name),
                Span(Class("bz-scheduler-hint"), Text(() => Status(m, id)))),
            new BzButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ButtonSize.IconSm,
                OnClick = () => SchedulerChromeKit.AfterKey(() => Retry(id)),
                Disabled = new Prop<bool>(() => !on.Value),
                Attributes = [Attr("data-scheduler", "refetch"), Attr("aria-label", () => m.T(ChromeText.Refetch) + " · " + name), Attr("title", () => m.T(ChromeText.Refetch))],
                ChildContent = new Slot(() => new BzIcon { Icon = SchedulerIcons.Refresh }),
            },
            new BzSwitch
            {
                Checked = on,
                AriaLabelledBy = labelId,
                OnCheckedChange = v => SchedulerChromeKit.AfterKey(() =>
                {
                    _loader.SetEnabled(id, v);
                    on.Value = _loader.IsEnabled(id);
                }),
                Attributes = [Attr("data-scheduler", "source-switch")],
            });
    }

    // "120 events loaded", or why it failed, or that it is off.
    private string Status(TimelineModel m, string id)
    {
        _ = _failures.Value;
        _ = _loader.Held.Value;
        _ = m.Revision.Value;
        if (_failed.TryGetValue(id, out var a))
        {
            return m.F(ChromeText.SourceFailedWhy, _options.NameOf(id), Reason(a.Error));
        }

        if (!Enabled(id).Value)
        {
            return m.T(ChromeText.Off);
        }

        var n = 0;
        var events = m.Schedule.Events;
        for (var i = 0; i < events.Count; i++)
        {
            if (!events[i].IsRemoved && _loader.SourceOf(i) == id)
            {
                n++;
            }
        }

        return m.F(ChromeText.HeldCount, Thousands(n));
    }

    private Node SaveButton(TimelineModel m)
    {
        string Label()
        {
            _ = SaveState.Value;
            return SaveState.Value switch
            {
                SchedulerSaveState.Saving => m.T(ChromeText.Saving),
                SchedulerSaveState.Saved => m.T(ChromeText.Saved),
                SchedulerSaveState.Failed => m.T(ChromeText.Retry),
                _ => m.T(ChromeText.Save),
            };
        }

        string Name() => SaveState.Value == SchedulerSaveState.Failed
            ? m.F(ChromeText.SaveFailed, SaveError.Value)
            : _pending.Value == 0 ? m.T(ChromeText.NothingToSave) : m.T(ChromeText.SaveChanges) + " · " + m.F(ChromeText.Unsaved, Thousands(_pending.Value));

        return BzSchedulerToolbar.Tip(m, new BzButton
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Sm,
            OnClick = () => _ = Save(),
            Disabled = new Prop<bool>(() => SaveState.Value == SchedulerSaveState.Saving || (_pending.Value == 0 && SaveState.Value != SchedulerSaveState.Failed) || m.ReadOnly.Value),
            Attributes =
            [
                Class("bz-scheduler-save"),
                Attr("data-scheduler", "save"),
                Attr("data-state", () => SaveState.Value.ToString().ToLowerInvariant()),
                Attr("aria-label", Name),
            ],
            ChildContent = new Slot(() => new Content[]
            {
                new BzIcon { Icon = SchedulerIcons.Save },
                Span(Class("bz-scheduler-save-label"), Text(Label)),
                Span(
                    Class("bz-scheduler-count"),
                    Attr("data-scheduler", "pending"),
                    Attr("aria-hidden", "true"),
                    Attr("hidden", () => _pending.Value > 0 ? null : ""),
                    Text(() => Thousands(_pending.Value))),
            }),
        }, Name);
    }

    internal static string Thousands(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary><c>chrome.UseSources(loader, options)</c>.</summary>
public static class SchedulerSourcesExtensions
{
    /// <summary>
    /// Adds the sources part (<see cref="BzSchedulerSources"/>) for <paramref name="loader"/>: make <paramref name="options"/> first
    /// and pass <see cref="SchedulerSourcesOptions.Hook"/> to the loader so that failures reach it.
    /// </summary>
    public static BzSchedulerSources UseSources(this BzSchedulerChrome chrome, SourceLoader loader, SchedulerSourcesOptions? options = null) =>
        chrome.Use(new BzSchedulerSources(loader, options));
}
