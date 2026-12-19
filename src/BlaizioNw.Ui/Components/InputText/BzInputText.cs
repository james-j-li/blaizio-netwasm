// Port of Blaizio.Ui/Components/InputText/BzInputText.razor.
// Left out: Blazor's @bind-Value plumbing (here Value / DefaultValue / OnValueChange), FocusAsync's
// FocusOptions (here Focus(), the field already being in the DOM when a caller holds it), and the
// JSDisconnectedException handling. PreventKeys, AutoFocus and AutoSelect are the same declarative
// attributes, served by core.ts's document guards, which the field loads when it uses one.
using System;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// Styled text field: one control for single- and multi-line input. Single-line by default; it is a
/// <c>&lt;textarea&gt;</c> the moment <see cref="Rows"/> is given. Pure styling over the native
/// element: structural utilities plus the <c>bz-input</c> / <c>bz-textarea</c> hook, the style sheet
/// carries the look (including <c>aria-invalid</c>). The value updates live, or after a typing pause
/// when <see cref="DebounceDelay"/> is set.
/// </summary>
public sealed class BzInputText : Component
{
    /// <summary>Controlled text. Leave unset for uncontrolled.</summary>
    public Signal<string>? Value { get; set; }

    /// <summary>Initial text when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Called with the new text on every input (or after the <see cref="DebounceDelay"/> pause).</summary>
    public Action<string>? OnValueChange { get; set; }

    /// <summary>
    /// Milliseconds of typing pause before the value changes; each keystroke restarts the wait. <c>0</c>
    /// (the default) changes it on every input. Text still waiting is committed at once when the field
    /// loses focus or Enter is pressed.
    /// </summary>
    public int DebounceDelay { get; set; }

    /// <summary>The <c>type</c> attribute (<c>email</c>, <c>password</c>, ...). Single-line only.</summary>
    public string? Type { get; set; }

    /// <summary>Visible rows. A positive value makes the field a <c>&lt;textarea&gt;</c> that still grows with its content.</summary>
    public int? Rows { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>The <c>maxlength</c> attribute.</summary>
    public int? MaxLength { get; set; }

    public Prop<bool> Disabled { get; set; }

    /// <summary>Focusable and selectable, but not editable.</summary>
    public bool ReadOnly { get; set; }

    public bool Required { get; set; }

    /// <summary>The field gained focus.</summary>
    public Action? OnFocus { get; set; }

    /// <summary>The field lost focus (after any pending text was committed).</summary>
    public Action? OnBlur { get; set; }

    /// <summary>Every key press, after Enter has committed any pending text.</summary>
    public Action<DomEvent>? OnKeyDown { get; set; }

    /// <summary>
    /// Key combos whose browser default is suppressed, so they reach <see cref="OnKeyDown"/> without
    /// the browser also acting: comma-separated, modifiers joined to a key with <c>+</c>, matched
    /// exactly (<c>"enter"</c>, <c>"mod+s"</c>, <c>"alt+arrowup, alt+arrowdown"</c>; <c>mod</c> is Cmd
    /// on macOS and Ctrl elsewhere). Done in the browser, before C# sees the key.
    /// </summary>
    public string? PreventKeys { get; set; }

    /// <summary>Focus the field when it appears, also when it appears later (in a dialog, behind a condition).</summary>
    public bool AutoFocus { get; set; }

    /// <summary>Select the whole value whenever the field gains focus (replace-on-type).</summary>
    public bool AutoSelect { get; set; }

    private Element? _element;

    /// <summary>Focuses the field. Call from an event handler or <c>OnMount</c>.</summary>
    public void Focus() => _element?.Focus();

    internal const string InputClasses =
        "bz-input w-full min-w-0 outline-none file:inline-flex file:border-0 file:bg-transparent " +
        "file:text-foreground placeholder:text-muted-foreground disabled:pointer-events-none " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    internal const string TextareaClasses =
        "bz-textarea flex field-sizing-content min-h-16 w-full outline-none " +
        "placeholder:text-muted-foreground disabled:cursor-not-allowed disabled:opacity-50";

    protected override Node Build()
    {
        var state = new Controllable<string>(Value, DefaultValue, OnValueChange);
        var debounce = new Debouncer(DebounceDelay, state);
        OnCleanup(debounce.Cancel);

        var (onFocus, onBlur, onKeyDown) = (OnFocus, OnBlur, OnKeyDown);
        var disabled = Disabled;
        var multiline = Rows is > 0;

        if (PreventKeys is not null || AutoFocus || AutoSelect)
        {
            BzGuards.Install();
        }

        Content[] attrs =
        [
            Html.Value(() => state.Value),
            multiline ? Attr("rows", Rows!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)) : Spread(),
            !multiline && Type is not null ? Attr("type", Type) : Spread(),
            Placeholder is not null ? Attr("placeholder", Placeholder) : Spread(),
            MaxLength is { } max ? Attr("maxlength", max.ToString(System.Globalization.CultureInfo.InvariantCulture)) : Spread(),
            Attr("disabled", () => disabled.Value ? "" : null),
            ReadOnly ? Attr("readonly", "") : Spread(),
            Required ? Attr("required", "") : Spread(),
            Attr("data-slot", multiline ? "textarea" : "input"),
            PreventKeys is not null ? Attr("data-bz-prevent-keys", PreventKeys) : Spread(),
            AutoFocus ? Attr("data-bz-autofocus", "") : Spread(),
            AutoSelect ? Attr("data-bz-autoselect", "") : Spread(),
            Primitive.Splat(Attributes, multiline ? TextareaClasses : InputClasses),
            OnInput(e => debounce.Input(e.Value)),
            On("focusin", () => onFocus?.Invoke()),
            On("focusout", () =>
            {
                debounce.Flush();
                onBlur?.Invoke();
            }),
            Html.OnKeyDown(e =>
            {
                if (e.Key == "Enter")
                {
                    debounce.Flush();
                }

                onKeyDown?.Invoke(e);
            }),
        ];
        // A textarea's value is its text in HTML, so a prerendered or server-rendered page writes it there: the
        // first render has the same text, or hydration would throw that page's text away (and the value with it,
        // until the property is set again). Empty text is written as nothing, so none is added for it.
        var initial = multiline ? state.Signal.Peek() : null;
        _element = multiline
            ? Textarea(string.IsNullOrEmpty(initial) ? attrs : [.. attrs, initial])
            : Input(attrs);
        return _element;
    }

    // The debounced commit: each keystroke restarts the wait, so only the text as it stands after the
    // pause is committed. The DOM keeps the user's live text in between.
    private sealed class Debouncer(int delay, Controllable<string> state)
    {
        private CancellationTokenSource? _cts;
        private string _pending = "";
        private bool _hasPending;

        public void Input(string text)
        {
            if (delay <= 0)
            {
                state.Set(text);
                return;
            }

            Cancel();
            _cts = new CancellationTokenSource();
            (_pending, _hasPending) = (text, true);
            _ = WaitAsync(_cts.Token);
        }

        private async Task WaitAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(delay, token);
            }
            catch (OperationCanceledException)
            {
                return;   // superseded by a newer keystroke, or flushed
            }

            Scheduler.Batch(Flush);
        }

        /// <summary>Commits the text still waiting on the pause, now.</summary>
        public void Flush()
        {
            if (!_hasPending)
            {
                return;
            }

            var text = _pending;
            (_pending, _hasPending) = ("", false);
            Cancel();
            state.Set(text);
        }

        public void Cancel()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
    }
}
