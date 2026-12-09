// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How <see cref="BzReleaseNotes"/> lays out its entries.</summary>
public enum ReleaseNotesLayout
{
    /// <summary>A line down the side with a dot per release; on wide screens the version and date sit in a column of their own.</summary>
    Timeline,

    /// <summary>One card per release.</summary>
    Cards,
}

/// <summary>
/// One release: its version (an anchor others can link to, <c>#v1-2-0</c>), date, title and "New"
/// mark, then its sections, each tagged with its kind and rendered with <see cref="BzMarkdown"/>.
/// </summary>
public sealed class BzReleaseNote : Component
{
    public ReleaseEntry? Entry { get; set; }

    /// <summary>Shows only the sections of one kind (tracked); null shows them all.</summary>
    public Prop<ChangeKind?> Filter { get; set; }

    /// <summary>Marks the entry "New" (tracked).</summary>
    public Prop<bool> IsNew { get; set; }

    public ReleaseNotesLayout Layout { get; set; } = ReleaseNotesLayout.Timeline;

    /// <summary>The heading level of the version, 2 to 4. Default 3.</summary>
    public int HeadingLevel { get; set; } = 3;

    internal static string FormatDate(DateTime date) =>
        date.ToString("d MMM yyyy", CultureInfo.CurrentCulture);

    protected override Node Build()
    {
        var entry = Entry ?? new ReleaseEntry("", null, null, []);
        var filter = Filter;
        var isNew = IsNew;
        var timeline = Layout == ReleaseNotesLayout.Timeline;
        var tag = "h" + Math.Clamp(HeadingLevel, 2, 4);

        IReadOnlyList<ReleaseSection> Sections()
        {
            var kind = filter.Value;
            return kind is null ? entry.Sections : entry.Sections.Where(s => s.Kind == kind).ToList();
        }

        Content Meta() => Div(
            Attr("data-slot", "release-note-meta"),
            Class(timeline
                ? "flex flex-wrap items-center gap-x-2 gap-y-1 md:sticky md:top-4 md:flex-col md:items-start md:self-start"
                : "flex flex-wrap items-center gap-x-2 gap-y-1"),
            El(tag,
                Attr("id", entry.Anchor + "-v"),
                Attr("data-slot", "release-note-version"),
                Class("m-0 text-base font-semibold tracking-tight"),
                A(Attr("href", "#" + entry.Anchor), Class("text-foreground no-underline hover:underline underline-offset-4"),
                    entry.IsUnreleased ? "Unreleased" : entry.Version)),
            entry.Date is { } date
                ? El("time", Attr("datetime", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)), Class("text-sm text-muted-foreground"), FormatDate(date))
                : Spread(),
            Div(Class("flex flex-wrap items-center gap-1.5"),
                entry.Prerelease ? new BzBadge { Variant = BadgeVariant.Outline, ChildContent = new Slot(() => "Prerelease") }.Render() : Spread(),
                When(() => isNew.Value, () => new BzBadge
                {
                    Variant = BadgeVariant.Default,
                    Attributes = [Attr("data-slot", "release-note-new")],
                    ChildContent = new Slot(() => "New"),
                }.Render())));

        Content Body() => Div(
            Attr("data-slot", "release-note-body"),
            Class("flex min-w-0 flex-col gap-4"),
            entry.Title is { } title ? P(Class("m-0 text-base font-medium"), title) : Spread(),
            entry.Summary is { } summary
                ? new BzMarkdown { Text = summary, Attributes = [Class("text-muted-foreground")] }.Render()
                : Spread(),
            Each(Sections, s => s, s => Div(
                Attr("data-slot", "release-note-section"),
                Attr("data-kind", s.Kind.ToString().ToLowerInvariant()),
                Class("flex min-w-0 flex-col items-start gap-2"),
                new BzChangeTag { Kind = s.Kind, Label = s.Heading },
                new BzMarkdown { Text = s.Markdown, Attributes = [Class("w-full")] })),
            entry.Href is { } href
                ? A(Attr("href", href), Attr("target", "_blank"), Attr("rel", "noopener"),
                    Class("inline-flex min-h-11 items-center self-start text-sm text-primary underline-offset-4 hover:underline md:min-h-0"),
                    entry.IsUnreleased ? "Compare with the last release" : "View release")
                : Spread());

        return El("article",
            Attr("id", entry.Anchor),
            Attr("data-slot", "release-note"),
            Attr("data-layout", timeline ? "timeline" : "cards"),
            Attr("data-version", entry.Version),
            Attr("data-new", () => isNew.Value ? "true" : null),
            Attr("aria-labelledby", entry.Anchor + "-v"),
            Primitive.Splat(Attributes, timeline
                ? "bz-release-note relative flex min-w-0 scroll-mt-20 flex-col gap-3 border-s border-border ps-6 pb-10 last:pb-0 md:grid md:grid-cols-[9rem_minmax(0,1fr)] md:gap-8 " +
                  "before:absolute before:-start-[5px] before:top-1.5 before:size-2.5 before:rounded-full before:border-2 before:border-background before:bg-muted-foreground/60 " +
                  "data-[new=true]:before:bg-primary"
                : "bz-release-note flex min-w-0 scroll-mt-20 flex-col gap-4 rounded-xl border border-border bg-card p-4 text-card-foreground shadow-xs sm:p-6"),
            Meta(),
            Body());
    }
}
