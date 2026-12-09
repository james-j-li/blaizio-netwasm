// New here (not in upstream Blaizio): a one-line account of a finished reply, from its ChatRun.
using System;
using System.Collections.Generic;
using NetWasm.UI;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How much of a reply's <see cref="ChatRun"/> <see cref="BzChat"/> shows under it.</summary>
public enum ChatUsageDetail
{
    /// <summary>Nothing (the default): the panel looks as it always has.</summary>
    None,

    /// <summary>A quiet <see cref="BzRunSummary"/> line: tokens, duration, tool calls, and the cost when <see cref="BzChat.Pricing"/> is set.</summary>
    Summary,

    /// <summary>The summary with the model's name; a press on it raises <see cref="BzChat.OnRunOpen"/>, to open your run inspector.</summary>
    Full,
}

/// <summary>
/// A quiet one-line summary of a finished reply: "Stopped" when the person stopped it, tokens in and
/// out ("1.8k in · 320 out"), how long it took, the number of tool calls, the guardrails (a shield
/// and "passed", or "blocked" when one said no), and what it cost when a <see cref="Pricing"/> table
/// knows the model. Each figure shows only when the run has it. With <see cref="OnOpen"/> it is a button.
/// </summary>
public sealed class BzRunSummary : Component
{
    /// <summary>The run to sum up. Required.</summary>
    public ChatRun? Run { get; set; }

    /// <summary>The app's price list. Without it, or when it does not know the model, no cost shows.</summary>
    public ChatPricing? Pricing { get; set; }

    /// <summary>Lead with the model's name.</summary>
    public bool ShowModel { get; set; }

    /// <summary>Makes the line a button that calls this (open a run inspector, say).</summary>
    public Action? OnOpen { get; set; }

    /// <summary>The open button's name for screen readers. Defaults to "Run details".</summary>
    public string OpenLabel { get; set; } = "Run details";

    /// <summary>Leads the line of a run the person stopped (<see cref="ChatRun.Stopped"/>). Defaults to "Stopped".</summary>
    public string StoppedLabel { get; set; } = "Stopped";

    /// <summary>Beside the shield when every <see cref="ChatRunStepKind.Guardrail"/> step passed. Defaults to "passed".</summary>
    public string GuardrailPassedLabel { get; set; } = "passed";

    /// <summary>Beside the shield when a guardrail blocked (<see cref="ChatRunStepStatus.Blocked"/>). Defaults to "blocked".</summary>
    public string GuardrailBlockedLabel { get; set; } = "blocked";

    /// <summary>What screen readers hear before the guardrail word. Defaults to "Guardrails".</summary>
    public string GuardrailsLabel { get; set; } = "Guardrails";

    internal const string BaseClasses =
        "bz-run-summary inline-flex min-w-0 max-w-full flex-wrap items-center gap-x-1.5 gap-y-0.5 text-xs font-normal " +
        "tabular-nums text-muted-foreground";

    internal const string ButtonClasses =
        "cursor-pointer rounded-sm outline-none transition-colors hover:text-foreground " +
        "focus-visible:ring-[3px] focus-visible:ring-ring/50";

    protected override Node Build()
    {
        var run = Run ?? throw new InvalidOperationException("BzRunSummary needs a Run.");
        var (pricing, showModel, onOpen, openLabel, stoppedLabel) = (Pricing, ShowModel, OnOpen, OpenLabel, StoppedLabel);
        var (passedLabel, blockedLabel, guardrailsLabel) = (GuardrailPassedLabel, GuardrailBlockedLabel, GuardrailsLabel);

        // The figures, in reading order; each is (slot, text).
        IReadOnlyList<(string Slot, string Text)> Items()
        {
            var items = new List<(string, string)>();
            if (run.Stopped)
            {
                items.Add(("run-summary-stopped", stoppedLabel));
            }

            if (showModel && run.Model is { Length: > 0 } model)
            {
                items.Add(("run-summary-model", model));
            }

            if (run.InputTokens is not null || run.OutputTokens is not null)
            {
                var input = (run.InputTokens ?? 0) + (run.CachedInputTokens ?? 0);
                items.Add(("run-summary-tokens", ChatFormat.Count(input) + " in · " + ChatFormat.Count(run.OutputTokens ?? 0) + " out"));
            }

            if (run.Duration is { } duration)
            {
                items.Add(("run-summary-duration", ChatFormat.Duration(duration)));
            }

            if (run.ToolCount is var tools and > 0)
            {
                items.Add(("run-summary-tools", tools == 1 ? "1 tool" : tools.ToString(System.Globalization.CultureInfo.InvariantCulture) + " tools"));
            }

            if (Guardrails() is { } verdict)
            {
                items.Add(("run-summary-guardrails", verdict));
            }

            if (pricing?.Cost(run) is { } cost)
            {
                items.Add(("run-summary-cost", pricing.Format(cost)));
            }

            return items;
        }

        // "blocked" when a guardrail said no, "passed" when every one ended and passed, null otherwise.
        string? Guardrails()
        {
            var (any, passed) = (false, true);
            foreach (var step in run.Steps)
            {
                if (step.Kind != ChatRunStepKind.Guardrail)
                {
                    continue;
                }

                any = true;
                if (step.Status == ChatRunStepStatus.Blocked)
                {
                    return blockedLabel;
                }

                passed &= step.Status == ChatRunStepStatus.Done;
            }

            return any && passed ? passedLabel : null;
        }

        string Detail()
        {
            var parts = new List<string>();
            if (run.Model is { Length: > 0 } model)
            {
                parts.Add(model);
            }

            if (run.CachedInputTokens is > 0 and var cached)
            {
                parts.Add(ChatFormat.Count(cached) + " input tokens from cache");
            }

            if (run.TimeToFirstText is { } first)
            {
                parts.Add("first text after " + ChatFormat.Duration(first));
            }

            return string.Join(", ", parts);
        }

        IReadOnlyList<(int Index, string Slot, string Text)> Keyed()
        {
            var items = Items();
            var keyed = new (int Index, string Slot, string Text)[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                keyed[i] = (i, items[i].Slot, items[i].Text);
            }

            return keyed;
        }

        Content Body() => Each(
            Keyed,
            item => item.Index + "|" + item.Slot + "|" + item.Text,
            item => Span(Class("contents"),
                item.Index > 0 ? Span(Attr("aria-hidden", "true"), Class("text-muted-foreground/60"), "·") : Spread(),
                item.Slot == "run-summary-guardrails"
                    ? Span(Attr("data-slot", item.Slot), Attr("data-state", item.Text == blockedLabel ? "blocked" : "passed"),
                        Class("inline-flex items-center gap-1 whitespace-nowrap data-[state=blocked]:font-medium data-[state=blocked]:text-foreground"),
                        new BzIcon { Icon = BzGlyphs.Shield, Attributes = [Class("size-3.5 shrink-0"), Attr("aria-hidden", "true")] },
                        Span(Class("sr-only"), guardrailsLabel + " "),
                        item.Text)
                    : Span(Attr("data-slot", item.Slot), Class("whitespace-nowrap"), item.Text)));

        return onOpen is null
            ? Div(
                Attr("data-slot", "run-summary"),
                Attr("title", () => Detail() is { Length: > 0 } d ? d : null),
                Primitive.Splat(Attributes, BaseClasses),
                Body())
            : Button(
                Attr("type", "button"),
                Attr("data-slot", "run-summary"),
                Attr("aria-label", () => openLabel + ": " + string.Join(", ", Map(Items(), guardrailsLabel))),
                Attr("title", () => Detail() is { Length: > 0 } d ? d : null),
                Primitive.Splat(Attributes, BaseClasses + " " + ButtonClasses),
                OnClick(onOpen),
                Body());

        static IEnumerable<string> Map(IReadOnlyList<(string Slot, string Text)> items, string guardrails)
        {
            foreach (var item in items)
            {
                yield return item.Slot == "run-summary-guardrails" ? guardrails + " " + item.Text : item.Text;
            }
        }
    }
}
