// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A changelog people can read: releases newest first, as a timeline or as cards, with filter chips
/// by kind of change, a search, "New" marks on releases since the one a person last saw, and a limit
/// with "Show older". Give it <see cref="Entries"/>, or a Keep a Changelog file as
/// <see cref="Changelog"/> (parsed by <see cref="ReleaseNotesParser"/>).
/// </summary>
public sealed class BzReleaseNotes : Component
{
    public IReadOnlyList<ReleaseEntry>? Entries { get; set; }

    /// <summary>A changelog in Keep a Changelog form, used when <see cref="Entries"/> is not set.</summary>
    public string? Changelog { get; set; }

    public ReleaseNotesLayout Layout { get; set; } = ReleaseNotesLayout.Timeline;

    /// <summary>The kind of change shown (controlled); null shows every kind.</summary>
    public Signal<ChangeKind?>? Filter { get; set; }

    public Action<ChangeKind?>? OnFilterChange { get; set; }

    /// <summary>Shows the filter chips (one per kind the releases use). On by default.</summary>
    public bool ShowFilter { get; set; } = true;

    /// <summary>The search text (controlled).</summary>
    public Signal<string>? Search { get; set; }

    /// <summary>Shows the search box. On by default.</summary>
    public bool ShowSearch { get; set; } = true;

    /// <summary>The version the person last saw (tracked): newer releases are marked "New".</summary>
    public Prop<string?> LatestSeen { get; set; }

    /// <summary>How many releases show before "Show older". Null shows them all.</summary>
    public int? Limit { get; set; }

    /// <summary>Shows the "Unreleased" entry, if the changelog has one. On by default.</summary>
    public bool ShowUnreleased { get; set; } = true;

    /// <summary>The heading level of each version, 2 to 4. Default 3.</summary>
    public int HeadingLevel { get; set; } = 3;

    private static readonly ChangeKind[] Kinds = [ChangeKind.Added, ChangeKind.Changed, ChangeKind.Fixed, ChangeKind.Removed, ChangeKind.Deprecated, ChangeKind.Security];

    internal const string ChipClasses =
        "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-full border border-border bg-background px-3 text-sm font-medium " +
        "text-muted-foreground outline-none transition-colors hover:bg-muted hover:text-foreground focus-visible:ring-2 " +
        "focus-visible:ring-ring/50 aria-pressed:border-primary aria-pressed:bg-primary aria-pressed:text-primary-foreground pointer-coarse:h-11 pointer-coarse:px-4";

    protected override Node Build()
    {
        var all = (Entries ?? ReleaseNotesParser.Parse(Changelog))
            .Where(e => ShowUnreleased || !e.IsUnreleased)
            .ToList();
        var filter = new Controllable<ChangeKind?>(Filter, null, OnFilterChange);
        var search = Search ?? new Signal<string>("");
        var latestSeen = LatestSeen;
        var (layout, limit, headingLevel) = (Layout, Limit, HeadingLevel);
        var expanded = new Signal<bool>(false);
        var kinds = Kinds.Where(k => all.Any(e => e.Sections.Any(s => s.Kind == k))).ToArray();

        var matching = new Computed<IReadOnlyList<ReleaseEntry>>(() => ReleaseNotes.Filter(all, filter.Value, search.Value));

        IReadOnlyList<ReleaseEntry> Visible()
        {
            var list = matching.Value;
            return limit is { } n && !expanded.Value && list.Count > n ? list.Take(n).ToList() : list;
        }

        int Hidden() => limit is { } n && !expanded.Value ? Math.Max(0, matching.Value.Count - n) : 0;

        Content Chip(ChangeKind? kind, string label) => Button(
            Attr("type", "button"),
            Attr("data-slot", "release-notes-chip"),
            Attr("data-kind", kind?.ToString().ToLowerInvariant() ?? "all"),
            Attr("aria-pressed", () => filter.Value == kind ? "true" : "false"),
            Class(ChipClasses),
            On("click", () => filter.Set(kind)),
            label);

        var controls = !ShowFilter && !ShowSearch ? null : Div(
            Attr("data-slot", "release-notes-controls"),
            Class("flex min-w-0 flex-col gap-3 lg:flex-row lg:items-start"),
            ShowFilter && kinds.Length > 1
                ? Div(
                    Attr("role", "group"),
                    Attr("aria-label", "Kind of change"),
                    Attr("data-slot", "release-notes-filter"),
                    // One row that swipes sideways on a narrow screen, inside itself.
                    Class("-mx-1 flex min-w-0 gap-1.5 overflow-x-auto px-1 py-0.5 [scrollbar-width:none] sm:flex-wrap sm:overflow-visible lg:flex-1"),
                    Chip(null, "All"),
                    Spread(kinds.Select(k => Chip(k, k.ToString())).ToArray()))
                : Spread(),
            ShowSearch
                ? new BzInputText
                {
                    Value = search,
                    Type = "search",
                    Placeholder = "Search changes",
                    DebounceDelay = 150,
                    Attributes =
                    [
                        Attr("aria-label", "Search changes"),
                        Attr("data-slot", "release-notes-search"),
                        Class("h-9 w-full rounded-md border border-input bg-transparent px-3 text-base shadow-xs sm:text-sm lg:w-56 lg:shrink-0 pointer-coarse:h-11"),
                    ],
                }.Render()
                : Spread());

        return Div(
            Attr("data-slot", "release-notes"),
            Attr("data-layout", layout == ReleaseNotesLayout.Timeline ? "timeline" : "cards"),
            Primitive.Splat(Attributes, "bz-release-notes flex min-w-0 flex-col gap-6"),
            controls ?? Spread(),
            Div(Attr("data-slot", "release-notes-count"), Attr("aria-live", "polite"), Class("sr-only"),
                Text(() => matching.Value.Count == 1 ? "1 release" : matching.Value.Count + " releases")),
            Div(
                Attr("data-slot", "release-notes-list"),
                Class(layout == ReleaseNotesLayout.Timeline ? "flex min-w-0 flex-col ps-1.5" : "flex min-w-0 flex-col gap-4"),
                Each(Visible, e => e, e => new BzReleaseNote
                {
                    Entry = e,
                    Layout = layout,
                    HeadingLevel = headingLevel,
                    Filter = new Prop<ChangeKind?>(() => filter.Value),
                    IsNew = new Prop<bool>(() => ReleaseNotes.IsNew(e, latestSeen.Value)),
                }.Render())),
            When(() => matching.Value.Count == 0, () => Div(
                Attr("data-slot", "release-notes-empty"),
                Class("flex flex-col items-center gap-3 rounded-xl border border-dashed border-border px-4 py-10 text-center text-sm text-muted-foreground"),
                P(Class("m-0"), "No changes match."),
                new BzButton
                {
                    Variant = ButtonVariant.Outline,
                    Size = ButtonSize.Sm,
                    Attributes = [Class("pointer-coarse:h-11")],
                    OnClick = () =>
                    {
                        filter.Set(null);
                        search.Value = "";
                    },
                    ChildContent = new Slot(() => "Clear filters"),
                }.Render())),
            When(() => Hidden() > 0, () => new BzButton
            {
                Variant = ButtonVariant.Outline,
                Attributes = [Attr("data-slot", "release-notes-more"), Class("self-center pointer-coarse:h-11")],
                OnClick = () => expanded.Value = true,
                ChildContent = new Slot(() => (Content)Text(() => Hidden() == 1 ? "Show 1 older release" : $"Show {Hidden()} older releases")),
            }.Render()));
    }
}
