// Port of Blaizio.Ui/Components/Table/DataTableEditorHost.cs, IGridColumn.cs's IGridEditor and the
// text half of Blaizio.Base/Components/Table/CellBinding.cs (format, parse, clear, compare).
// Changed for NetWasm:
// - CellBinding compiled a getter, a setter and the DataAnnotations from a member expression. A
//   column's Property is a Func here (see BzDataTable.cs), so the setter is the column's Setter and
//   its rules are its Validate; what is left of the binding is CellText, the text round trip.
// - The host builds its control once per edit (the cell's editor is keyed by the session), from
//   signals: there is no IHandleEvent / StateHasChanged to steer. A form field built anew when code
//   sets its draft (SetValue) takes the new value, as upstream's Version did.
// - DateOnly and TimeOnly do not exist on netstandard2.1: the Date editor edits a DateTime (keeping
//   its time of day) through BzInputDate, the Time editor a TimeSpan through BzInputTime.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>How an editable cell takes its input, by the value's type.</summary>
internal enum CellEditorKind
{
    /// <summary>The value's type has no built-in editor; the column needs an editor template.</summary>
    None,

    /// <summary>A text box whose text parses back into the value: text, numbers, dates, times, ids.</summary>
    Text,

    /// <summary>A checkbox that flips in place (<see cref="bool"/>).</summary>
    Toggle,

    /// <summary>A pick from a fixed list (an <see cref="Enum"/>).</summary>
    Choice,
}

/// <summary>
/// The text round trip of one column's values (upstream's CellBinding without the member access):
/// the raw value as editing text in the current culture, no display format, and back.
/// </summary>
/// <typeparam name="TValue">The column's value type.</typeparam>
internal static class CellText<TValue>
{
    private static readonly Type s_type = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
    private static readonly bool s_nullableValue = Nullable.GetUnderlyingType(typeof(TValue)) is not null;

    /// <summary>The value's type with any <see cref="Nullable{T}"/> taken off.</summary>
    public static Type Type => s_type;

    /// <summary>The built-in editor the value's type gets.</summary>
    public static CellEditorKind Kind { get; } = KindOf(s_type);

    /// <summary>The <c>inputmode</c> hint for a text editor (<c>numeric</c> for unsigned whole numbers), or <see langword="null"/>.</summary>
    public static string? InputMode { get; } =
        System.Type.GetTypeCode(s_type) is TypeCode.Byte or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 && !s_type.IsEnum ? "numeric" : null;

    /// <summary>Whether <see langword="null"/> is a legal value (a <see cref="Nullable{T}"/> member).</summary>
    public static bool AllowsNull => s_nullableValue;

    /// <summary>An enum's names, for a pick list (a nullable enum starts with a blank one).</summary>
    public static IReadOnlyList<string> Choices()
    {
        if (Kind != CellEditorKind.Choice) return Array.Empty<string>();
        var choices = new List<string>();
        if (s_nullableValue) choices.Add(string.Empty);
        choices.AddRange(Enum.GetNames(s_type));
        return choices;
    }

    /// <summary>
    /// The value as editing text: the raw value with no display format, round-tripping through
    /// <see cref="TryParse"/>. Dates show the short date, plus the time when there is one; doubles
    /// use the round-trip form.
    /// </summary>
    public static string Format(TValue value, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        object? boxed = value;
        return boxed switch
        {
            null => string.Empty,
            string text => text,
            DateTime date => date.ToString(date.TimeOfDay == TimeSpan.Zero ? "d" : "G", culture),
            TimeSpan time => time.ToString(time.Seconds == 0 && time.Milliseconds == 0 ? @"hh\:mm" : @"hh\:mm\:ss", culture),
            double number => number.ToString("R", culture),
            float number => number.ToString("R", culture),
            bool flag => flag ? "TRUE" : "FALSE",
            Enum choice => choice.ToString(),
            IFormattable formattable => formattable.ToString(null, culture),
            _ => boxed.ToString() ?? string.Empty,
        };
    }

    /// <summary>
    /// Parses editing text back into a value. Text is taken as typed; blank text is
    /// <see langword="null"/> for a nullable member and an error otherwise. On failure
    /// <paramref name="error"/> holds a message naming <paramref name="displayName"/>, worded by
    /// <paramref name="messages"/> from the <see cref="CellParseError"/>, in English without it.
    /// </summary>
    public static bool TryParse(string? text, out TValue value, [NotNullWhen(false)] out string? error, string displayName,
        CultureInfo? culture = null, Func<CellParseError, string>? messages = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        text ??= string.Empty;

        if (s_type == typeof(string))
        {
            value = (TValue)(object)text;
            error = null;
            return true;
        }

        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            value = default!;
            if (s_nullableValue)
            {
                error = null;
                return true;
            }
            error = new CellParseError(CellParseErrorKind.Required, displayName, Array.Empty<string>()).Describe(messages);
            return false;
        }

        if (TryParseCore(s_type, trimmed, culture, out var parsed))
        {
            value = (TValue)parsed;
            error = null;
            return true;
        }

        value = default!;
        error = ParseError(s_type, displayName).Describe(messages);
        return false;
    }

    /// <summary>
    /// The value a cleared cell takes: an empty string for text, <see langword="null"/> for a nullable
    /// member. Returns <see langword="false"/> when the type has no empty value (a plain number, date or bool).
    /// </summary>
    public static bool TryGetClearValue(out TValue value)
    {
        if (s_type == typeof(string))
        {
            value = (TValue)(object)string.Empty;
            return true;
        }
        value = default!;
        return s_nullableValue || !typeof(TValue).IsValueType;
    }

    /// <summary>Value equality for change detection, with a <see langword="null"/> and an empty string counted as the same text.</summary>
    public static bool ValuesEqual(TValue a, TValue b)
    {
        if (a is string || b is string || (a is null && b is null))
            return string.Equals((a as string) ?? string.Empty, (b as string) ?? string.Empty, StringComparison.Ordinal);
        return EqualityComparer<TValue>.Default.Equals(a, b);
    }

    private static CellEditorKind KindOf(Type type)
    {
        if (type == typeof(bool)) return CellEditorKind.Toggle;
        if (type.IsEnum) return type.IsDefined(typeof(FlagsAttribute), inherit: false) ? CellEditorKind.Text : CellEditorKind.Choice;
        if (System.Type.GetTypeCode(type) is >= TypeCode.Char and <= TypeCode.Decimal or TypeCode.DateTime or TypeCode.String)
            return CellEditorKind.Text;
        if (type == typeof(DateTimeOffset) || type == typeof(TimeSpan) || type == typeof(Guid))
            return CellEditorKind.Text;
        return CellEditorKind.None;
    }

    private static bool TryParseCore(Type type, string text, CultureInfo culture, [NotNullWhen(true)] out object? value)
    {
        const NumberStyles Whole = NumberStyles.Integer | NumberStyles.AllowThousands;
        const NumberStyles Real = NumberStyles.Float | NumberStyles.AllowThousands;
        const DateTimeStyles Dates = DateTimeStyles.AllowWhiteSpaces;

        value = null;

        // Before the type-code switch: GetTypeCode reports an enum as its underlying integer type.
        if (type.IsEnum)
        {
            if (Enum.TryParse(type, text, ignoreCase: true, out var choice) && IsKnownEnumValue(type, choice!, text))
                value = choice;
            return value is not null;
        }

        switch (System.Type.GetTypeCode(type))
        {
            case TypeCode.Boolean:
                if (bool.TryParse(text, out var flag)) value = flag;
                else if (text is "1") value = true;
                else if (text is "0") value = false;
                break;
            case TypeCode.Char:
                if (text.Length == 1) value = text[0];
                break;
            case TypeCode.SByte when sbyte.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.Byte when byte.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.Int16 when short.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.UInt16 when ushort.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.Int32 when int.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.UInt32 when uint.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.Int64 when long.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.UInt64 when ulong.TryParse(text, Whole, culture, out var n): value = n; break;
            case TypeCode.Single when float.TryParse(text, Real, culture, out var n): value = n; break;
            case TypeCode.Double when double.TryParse(text, Real, culture, out var n): value = n; break;
            case TypeCode.Decimal when decimal.TryParse(text, Real, culture, out var n): value = n; break;
            case TypeCode.DateTime when DateTime.TryParse(text, culture, Dates, out var d): value = d; break;
            default:
                if (type == typeof(DateTimeOffset) && DateTimeOffset.TryParse(text, culture, Dates, out var offset)) value = offset;
                else if (type == typeof(TimeSpan) && TimeSpan.TryParse(text, culture, out var span)) value = span;
                else if (type == typeof(Guid) && Guid.TryParse(text, out var id)) value = id;
                break;
        }
        return value is not null;
    }

    // Enum.TryParse accepts any number ("42"); a choice editor should only take a declared name or
    // value. A flags enum takes combinations, so it only needs to parse.
    private static bool IsKnownEnumValue(Type type, object value, string text) =>
        type.IsDefined(typeof(FlagsAttribute), inherit: false) || Enum.IsDefined(type, value) ||
        !text.All(c => char.IsDigit(c) || c is '-' or '+');

    private static CellParseError ParseError(Type type, string name)
    {
        if (type.IsEnum)
            return new(CellParseErrorKind.Choice, name, Enum.GetNames(type));
        var kind = System.Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => CellParseErrorKind.Boolean,
            TypeCode.Char => CellParseErrorKind.Character,
            >= TypeCode.SByte and <= TypeCode.Decimal => CellParseErrorKind.Number,
            TypeCode.DateTime => CellParseErrorKind.Date,
            _ when type == typeof(DateTimeOffset) => CellParseErrorKind.Date,
            _ when type == typeof(TimeSpan) => CellParseErrorKind.Time,
            _ => CellParseErrorKind.Invalid,
        };
        return new(kind, name, Array.Empty<string>());
    }
}

/// <summary>
/// The editing half of an editable column, boxed to <see cref="object"/> so the grid can drive
/// columns of any value type: read, parse, validate and write, and render its editor - the built-in
/// control or the column's own template.
/// </summary>
/// <typeparam name="TItem">The row data type.</typeparam>
internal interface IGridEditor<TItem>
{
    /// <summary>
    /// The built-in control the column edits with, resolved from its <c>Editor</c> parameter and the
    /// value's type; <see cref="DataTableEditor.Auto"/> when only a template can edit it.
    /// </summary>
    DataTableEditor Kind { get; }

    /// <summary>Whether the column gives its own <c>EditorContent</c>, which replaces the built-in editor.</summary>
    bool HasTemplate { get; }

    /// <summary>Whether the column renders its cells with its own template (a bool column then keeps it instead of showing a checkbox).</summary>
    bool HasDisplayTemplate { get; }

    /// <summary>Whether a committed value can be assigned to the row (the column has a <c>Setter</c>).</summary>
    bool CanWrite { get; }

    /// <summary>The column's value type.</summary>
    Type ValueType { get; }

    /// <summary>Whether an empty value is legal: a nullable value type, or a reference type.</summary>
    bool AllowsNull { get; }

    /// <summary>The row's current value.</summary>
    object? Read(TItem item);

    /// <summary>A value as editing text: the raw value in the current culture, no display format.</summary>
    string Format(object? value);

    /// <summary>
    /// Parses editing text; on failure <paramref name="error"/> names <paramref name="displayName"/>,
    /// worded by <paramref name="messages"/> (the table's <c>EditParseErrorMessage</c>), in English without it.
    /// </summary>
    bool TryParse(string? text, string displayName, Func<CellParseError, string>? messages, out object? value,
        [NotNullWhen(false)] out string? error);

    /// <summary>The column's own Validate. Null when valid.</summary>
    string? Validate(TItem item, object? value, string displayName);

    /// <summary>Assigns the value to the row (only when <see cref="CanWrite"/>).</summary>
    void Write(TItem item, object? value);

    /// <summary>The value a cleared cell takes, when the type has one.</summary>
    bool TryGetClearValue(out object? value);

    /// <summary>Change detection (a null and an empty string are the same text).</summary>
    bool ValuesEqual(object? a, object? b);

    /// <summary>
    /// A pick list's value for typed text: the option whose label is the text, or with
    /// <paramref name="prefix"/> the first that starts with it (what typing over a cell picks).
    /// False when nothing matches or the column is no pick list.
    /// </summary>
    bool TryMatchOption(string text, bool prefix, out object? value);

    /// <summary>The built-in control (<see cref="Kind"/>) bound to the open edit's draft.</summary>
    Node RenderControl(DataTableEditorRequest request);

    /// <summary>The column's editor template bound to a draft (only when <see cref="HasTemplate"/>).</summary>
    Node RenderTemplate(
        TItem item,
        string columnKey,
        string? title,
        string? error,
        bool inDialog,
        DataTableEditActivation activation,
        Content[] attributes,
        Func<object?> read,
        Action<object?> write,
        Func<Task> commit,
        Func<Task> cancel);
}

/// <summary>Where a built-in editor renders.</summary>
internal enum DataTableEditorPlacement
{
    /// <summary>Over one cell (Cell mode).</summary>
    Cell,

    /// <summary>Over one cell of an open row (Row mode).</summary>
    Row,

    /// <summary>As a field of the form editor (Dialog and Drawer modes).</summary>
    Form,
}

/// <summary>One option of a built-in pick list: the key the select submits, its label and the value it stands for.</summary>
internal readonly record struct DataTableEditorOption<TValue>(string Key, string Label, TValue Value);

/// <summary>What the table hands a column to render one built-in editor bound to the open edit.</summary>
internal sealed class DataTableEditorRequest
{
    /// <summary>The column's title, for accessible names.</summary>
    public string Title { get; init; } = "";

    public DataTableEditorPlacement Placement { get; init; }

    /// <summary>The accessible name, or the field's wiring (id, aria-describedby, aria-invalid), for the control.</summary>
    public Content[] Attributes { get; init; } = [];

    /// <summary>The column's alignment: <c>start</c>, <c>center</c> or <c>end</c>.</summary>
    public string Align { get; init; } = "start";

    /// <summary>Form: this field takes the focus when the form opens.</summary>
    public bool Focus { get; init; }

    /// <summary>How the edit started, as this editor sees it (the typed text and the popup apply to the editor the edit started in).</summary>
    public DataTableEditActivation Activation { get; init; }

    /// <summary>The table's <c>EditorLabels</c>: the date and time editors' words, English while null.</summary>
    public DataTableEditorLabels? Labels { get; init; }

    /// <summary>The draft value, or the row's value while there is none.</summary>
    public Func<object?> ReadValue { get; init; } = () => null;

    /// <summary>Stores a new draft value.</summary>
    public Action<object?> WriteValue { get; init; } = _ => { };

    /// <summary>A text box's starting text, fixed for the whole edit.</summary>
    public Func<string?> ReadText { get; init; } = () => null;

    /// <summary>Stores a text box's text.</summary>
    public Action<string?> WriteText { get; init; } = _ => { };

    /// <summary>Commits the cell. Cell mode only: a pick from a list ends the edit.</summary>
    public Func<Task> Commit { get; init; } = () => Task.CompletedTask;
}

/// <summary>
/// One built-in editor of an editable column: a BzInputText, BzInputNumber, BzSelect, BzCheckbox,
/// BzSwitch, BzInputDate or BzInputTime bound to the open edit's draft. A text box keeps the text it
/// started from for the whole edit: what was typed lives in the browser, which sends it with the
/// commit (cells and rows), and in the session's text draft (a form), so no render can put the old
/// text back under the caret.
/// </summary>
/// <typeparam name="TValue">The column's value type.</typeparam>
internal static class DataTableEditorHost<TValue>
{
    // Over a cell, a control fills the editor rather than keeping its form height. Utility classes,
    // so they win over the styles' sizes (which sit in the components layer) and merge with the
    // control's own (a select trigger's w-fit, a number field's h-9). A date or time field never
    // squeezes below its natural width (in a narrow column the grid script takes the date's calendar
    // button away first).
    private const string Fill = "h-full min-h-0 w-full";
    private const string FillWide = "h-full min-h-0 w-max min-w-full shrink-0 gap-1 px-2";

    public static Node Render(DataTableEditorRequest request, DataTableEditor kind, IReadOnlyList<DataTableEditorOption<TValue>> options,
        string? inputMode, string noneLabel)
    {
        var inForm = request.Placement == DataTableEditorPlacement.Form;
        var labels = request.Labels ?? DataTableEditorLabels.English;
        var draft = request.ReadValue();
        var value = draft is TValue typed ? typed : default!;
        var align = request.Align switch
        {
            "end" => "text-end",
            "center" => "text-center",
            _ => null,
        };

        // Typed over (or cleared with Backspace): a date or time field starts empty, and the script
        // types the key into its first segment.
        if (request.Activation.TypedText is not null && kind is DataTableEditor.Date or DataTableEditor.Time)
        {
            request.WriteValue(null);
            draft = null;
            value = default!;
        }

        Content[] Attributes(bool textBox = false)
        {
            var list = new List<Content>(request.Attributes);
            // The dialog's first field: controls with no AutoFocus of their own are marked for it.
            if (inForm && request.Focus && kind is DataTableEditor.Select or DataTableEditor.Checkbox or DataTableEditor.Switch)
                list.Add(Attr("data-bz-autofocus", ""));
            if (textBox)
            {
                list.Add(Attr("autocomplete", "off"));
                list.Add(Attr("spellcheck", "false"));
                if (inputMode is not null) list.Add(Attr("inputmode", inputMode));
            }
            return list.ToArray();
        }

        void SetValue(TValue next) => request.WriteValue(next);

        switch (kind)
        {
            case DataTableEditor.Number:
                // Cells and rows: uncontrolled, the browser sends the field's text with the commit
                // (parsed the way a paste is). The form has no script reading it, so there the field
                // writes the draft as it changes.
                return new BzInputNumber<TValue>
                {
                    DefaultValue = value,
                    OnValueChange = inForm ? SetValue : null,
                    Buttons = inForm,
                    AutoFocus = inForm && request.Focus,
                    AutoSelect = inForm && request.Focus,
                    FieldClass = inForm ? null : align ?? "text-start",
                    Attributes = inForm ? [] : [Class(Fill)],
                    InputAttributes = Attributes(),
                }.Render();

            case DataTableEditor.Select:
                return RenderSelect(request, options, value, noneLabel, inForm, Attributes());

            case DataTableEditor.Checkbox:
                return new BzCheckbox
                {
                    DefaultChecked = value is true ? CheckedState.Checked : value is false ? CheckedState.Unchecked : CheckedState.Indeterminate,
                    OnCheckedChange = state => SetValue((TValue)(object)(state == CheckedState.Checked)),
                    Attributes = Attributes(),
                }.Render();

            case DataTableEditor.Switch:
                return new BzSwitch
                {
                    DefaultChecked = value is true,
                    OnCheckedChange = on => SetValue((TValue)(object)on),
                    Attributes = Attributes(),
                }.Render();

            case DataTableEditor.Date:
            {
                // A date's calendar popup: open from the start when the edit asks for it; a day
                // picked while it is open commits a cell.
                var calendarOpen = new Signal<bool>(request.Activation.OpenPopup);
                var timeOfDay = draft is DateTime start ? start.TimeOfDay : TimeSpan.Zero;
                return new BzInputDate
                {
                    DefaultValue = draft is DateTime date ? date.Date : null,
                    OnValueChange = day =>
                    {
                        // An incomplete date (a segment still empty) is no value: the draft turns
                        // null, which a column that needs a date refuses at the commit, while the
                        // field keeps the segments typed so far.
                        if (day is not { } picked)
                        {
                            request.WriteValue(null);
                            return;
                        }
                        SetValue((TValue)(object)picked.Date.Add(timeOfDay));
                        if (calendarOpen.Peek() && request.Placement == DataTableEditorPlacement.Cell) _ = request.Commit();
                    },
                    Format = DateSegments(CultureInfo.CurrentCulture),
                    ShowCalendar = true,
                    ShowIcon = false,
                    AutoFocus = inForm && request.Focus,
                    CalendarOpen = calendarOpen,
                    DayAriaLabel = labels.Day,
                    MonthAriaLabel = labels.Month,
                    YearAriaLabel = labels.Year,
                    CalendarButtonAriaLabel = labels.CalendarButton,
                    CalendarAriaLabel = labels.Calendar,
                    PreviousMonthAriaLabel = labels.PreviousMonth,
                    NextMonthAriaLabel = labels.NextMonth,
                    Attributes = [Class(inForm ? "w-full" : FillWide)],
                    InputAttributes = Attributes(),
                }.Render();
            }

            case DataTableEditor.Time:
                return new BzInputTime
                {
                    DefaultValue = draft is TimeSpan time ? time : null,
                    OnValueChange = time =>
                    {
                        if (time is { } next) SetValue((TValue)(object)next);
                        else request.WriteValue(null);
                    },
                    // The segmented face (not the native time input): typed digits land in a segment.
                    HourCycle = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('h')
                        ? InputTimeHourCycle.TwelveHour
                        : InputTimeHourCycle.TwentyFourHour,
                    ShowIcon = false,
                    AutoFocus = inForm && request.Focus,
                    HourAriaLabel = labels.Hour,
                    MinuteAriaLabel = labels.Minute,
                    MeridiemAriaLabel = labels.Meridiem,
                    AmLabel = labels.Am,
                    PmLabel = labels.Pm,
                    Attributes = [Class(inForm ? "w-full" : FillWide)],
                    InputAttributes = Attributes(),
                }.Render();

            default:
                return new BzInputText
                {
                    DefaultValue = request.ReadText() ?? "",
                    OnValueChange = text => request.WriteText(text),
                    AutoFocus = inForm && request.Focus,
                    AutoSelect = inForm && request.Focus,
                    Attributes = [inForm ? Spread() : Class(align is null ? Fill : Fill + " " + align), .. Attributes(textBox: true)],
                }.Render();
        }
    }

    private static Node RenderSelect(DataTableEditorRequest request, IReadOnlyList<DataTableEditorOption<TValue>> options, TValue value,
        string noneLabel, bool inForm, Content[] attributes)
    {
        string? selected = null;
        foreach (var option in options)
        {
            if (!EqualityComparer<TValue>.Default.Equals(option.Value, value)) continue;
            selected = option.Key;
            break;
        }

        return new BzSelect
        {
            DefaultValue = selected,
            // Opened by a double-click, F2, Space, Alt+ArrowDown or typing: the list is open from the
            // start, on the current option (the editor is new for each edit, so this applies once).
            DefaultOpen = request.Activation.OpenPopup,
            // A pick in a cell ends the cell's edit, as committing a typed value would; in a row or a
            // form it changes the draft only.
            OnValueChange = key =>
            {
                foreach (var option in options)
                {
                    if (option.Key != key) continue;
                    request.WriteValue(option.Value);
                    if (request.Placement == DataTableEditorPlacement.Cell) _ = request.Commit();
                    return;
                }
            },
            ChildContent = new Slot(() => new Content[]
            {
                new BzSelectTrigger
                {
                    Attributes = [Class(inForm ? "w-full" : Fill), .. attributes],
                    ChildContent = new Slot(() => new BzSelectValue()),
                },
                new BzSelectContent
                {
                    ChildContent = new Slot(() => options.Select(option => (Content)new BzSelectItem
                    {
                        Value = option.Key,
                        ChildContent = new Slot(() => option.Label.Length == 0 ? noneLabel : option.Label),
                    }).ToArray()),
                },
            }),
        }.Render();
    }

    // The culture's short date as BzInputDate segments: each run of d, M or y becomes dd, MM or yyyy,
    // separators kept ("M/d/yyyy" becomes "MM/dd/yyyy"). Anything it cannot read falls back to ISO.
    internal static string DateSegments(CultureInfo culture)
    {
        var pattern = culture.DateTimeFormat.ShortDatePattern;
        var format = new StringBuilder();
        var parts = 0;
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c is 'd' or 'M' or 'y')
            {
                var run = i;
                while (i + 1 < pattern.Length && pattern[i + 1] == c) i++;
                // dddd is a weekday name, not a day number.
                if (c == 'd' && i - run >= 2) return "yyyy-MM-dd";
                format.Append(c switch { 'd' => "dd", 'M' => "MM", _ => "yyyy" });
                parts++;
            }
            else if (!char.IsLetter(c) && c != '\'')
            {
                format.Append(c);
            }
        }
        var text = format.ToString().Trim();
        return parts == 3 ? text : "yyyy-MM-dd";
    }
}
