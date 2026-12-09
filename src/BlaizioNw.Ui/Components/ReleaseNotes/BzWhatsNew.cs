// New here (not in upstream Blaizio).
using System;
using System.Collections.Generic;
using System.Linq;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// A "What's new" button for an app's header: a dot shows while there is a release newer than the
/// one the person last saw, and a press opens the release notes in a side sheet (the full width of
/// a phone). Opening it counts as seeing the latest release:
/// <see cref="OnSeen"/> gets its version to store (local storage, the user's profile). Inside, the
/// releases since the last visit are marked "New".
/// </summary>
public sealed class BzWhatsNew : Component
{
    public IReadOnlyList<ReleaseEntry>? Entries { get; set; }

    /// <summary>A changelog in Keep a Changelog form, used when <see cref="Entries"/> is not set.</summary>
    public string? Changelog { get; set; }

    /// <summary>The version the person last saw (controlled). Null: they have seen none.</summary>
    public Signal<string?>? LatestSeen { get; set; }

    /// <summary>Called with the latest version when the notes open.</summary>
    public Action<string>? OnSeen { get; set; }

    /// <summary>The button's text. Empty shows the icon alone (it keeps "What's new" as its name).</summary>
    public string Label { get; set; } = "What's new";

    public ButtonVariant Variant { get; set; } = ButtonVariant.Ghost;

    /// <summary>How many releases the sheet shows before "Show older". Default 5.</summary>
    public int? Limit { get; set; } = 5;

    public ReleaseNotesLayout Layout { get; set; } = ReleaseNotesLayout.Timeline;

    protected override Node Build()
    {
        var entries = Entries ?? ReleaseNotesParser.Parse(Changelog);
        var latest = ReleaseNotes.Latest(entries);
        var seen = LatestSeen ?? new Signal<string?>(null);
        var onSeen = OnSeen;
        var open = new Signal<bool>(false);
        // What the person had seen when they opened the sheet: the marks inside keep it while it is open.
        var seenAtOpen = new Signal<string?>(seen.Peek());
        var label = Label;
        var (variant, limit, layout) = (Variant, Limit, Layout);

        bool HasNew() => latest is not null && (seen.Value is null || ReleaseNotes.CompareVersions(latest.Version, seen.Value) > 0);

        void Opened(bool value)
        {
            if (!value || latest is null)
            {
                return;
            }

            seenAtOpen.Value = seen.Peek();
            if (HasNewPeek())
            {
                seen.Value = latest.Version;
                onSeen?.Invoke(latest.Version);
            }
        }

        bool HasNewPeek() => latest is not null && (seen.Peek() is null || ReleaseNotes.CompareVersions(latest.Version, seen.Peek()) > 0);

        return Div(
            Attr("data-slot", "whats-new"),
            Primitive.Splat(Attributes, "bz-whats-new inline-flex"),
            new BzSheet
            {
                Open = open,
                OnOpenChange = Opened,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSheetTrigger
                    {
                        Variant = variant,
                        Size = label.Length == 0 ? ButtonSize.Icon : ButtonSize.Default,
                        Attributes =
                        [
                            Attr("data-slot", "whats-new-trigger"),
                            Attr("aria-label", () => HasNew() ? "What's new (new release)" : "What's new"),
                            Class("relative pointer-coarse:min-h-11 pointer-coarse:min-w-11"),
                        ],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzIcon { Icon = BzGlyphs.Gift },
                            label.Length == 0 ? Spread() : Span(label),
                            When(HasNew, () => Span(
                                Attr("data-slot", "whats-new-dot"),
                                Attr("aria-hidden", "true"),
                                Class("absolute end-1 top-1 size-2 rounded-full bg-primary ring-2 ring-background"))),
                        }),
                    },
                    new BzSheetContent
                    {
                        Attributes = [Attr("data-slot", "whats-new-sheet"), Class("w-full gap-0 sm:max-w-lg")],
                        ChildContent = new Slot(() => new Content[]
                        {
                            new BzSheetHeader
                            {
                                ChildContent = new Slot(() => new Content[]
                                {
                                    new BzSheetTitle { ChildContent = new Slot(() => "What's new") },
                                    new BzSheetDescription
                                    {
                                        ChildContent = new Slot(() => latest is null ? "No releases yet." : $"The latest release is {latest.Version}."),
                                    },
                                }),
                            },
                            Div(Class("min-h-0 flex-1 overflow-y-auto px-4 pb-6"),
                                new BzReleaseNotes
                                {
                                    Entries = entries,
                                    Layout = layout,
                                    Limit = limit,
                                    ShowUnreleased = false,
                                    ShowSearch = false,
                                    LatestSeen = new Prop<string?>(() => seenAtOpen.Value),
                                }),
                        }),
                    },
                }),
            });
    }
}
