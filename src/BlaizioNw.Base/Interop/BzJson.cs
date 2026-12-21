using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BlaizioNw;

/// <summary>
/// A parsed JSON value: what a script hands back to C# (callback arguments and results).
/// Hand-written rather than System.Text.Json, so the headless layer adds no serializer to the Wasm
/// module; the values Blaizio's scripts exchange are small (a side, an index, a few flags).
/// </summary>
public sealed class BzJsonValue
{
    public static readonly BzJsonValue Null = new(BzJsonKind.Null, null, 0, false, null, null);

    private readonly string? _string;
    private readonly double _number;
    private readonly bool _bool;
    private readonly List<BzJsonValue>? _items;
    private readonly Dictionary<string, BzJsonValue>? _props;

    private BzJsonValue(BzJsonKind kind, string? s, double n, bool b, List<BzJsonValue>? items, Dictionary<string, BzJsonValue>? props)
    {
        Kind = kind;
        _string = s;
        _number = n;
        _bool = b;
        _items = items;
        _props = props;
    }

    public BzJsonKind Kind { get; }

    /// <summary>The item at <paramref name="index"/> of an array, or <see cref="Null"/>.</summary>
    public BzJsonValue this[int index] =>
        _items is not null && index >= 0 && index < _items.Count ? _items[index] : Null;

    /// <summary>The property <paramref name="name"/> of an object, or <see cref="Null"/>.</summary>
    public BzJsonValue this[string name] =>
        _props is not null && _props.TryGetValue(name, out var v) ? v : Null;

    public int Count => _items?.Count ?? _props?.Count ?? 0;

    /// <summary>The property names of an object (none for any other kind), in no set order.</summary>
    public IEnumerable<string> Names => (IEnumerable<string>?)_props?.Keys ?? System.Array.Empty<string>();

    public string? AsString() => Kind == BzJsonKind.String ? _string : null;

    public double AsNumber(double fallback = 0) => Kind == BzJsonKind.Number ? _number : fallback;

    public int AsInt(int fallback = 0) => Kind == BzJsonKind.Number ? (int)_number : fallback;

    public bool AsBool(bool fallback = false) => Kind == BzJsonKind.Bool ? _bool : fallback;

    public IReadOnlyList<BzJsonValue> Items => (IReadOnlyList<BzJsonValue>?)_items ?? System.Array.Empty<BzJsonValue>();

    internal static BzJsonValue String(string s) => new(BzJsonKind.String, s, 0, false, null, null);
    internal static BzJsonValue Number(double n) => new(BzJsonKind.Number, null, n, false, null, null);
    internal static BzJsonValue Bool(bool b) => new(BzJsonKind.Bool, null, 0, b, null, null);
    internal static BzJsonValue Array(List<BzJsonValue> items) => new(BzJsonKind.Array, null, 0, false, items, null);
    internal static BzJsonValue Object(Dictionary<string, BzJsonValue> props) => new(BzJsonKind.Object, null, 0, false, null, props);

    /// <summary>Parses <paramref name="json"/>; <see cref="Null"/> for null or empty input.</summary>
    public static BzJsonValue Parse(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return Null;
        }

        var p = new Parser(json!);
        var value = p.Value();
        p.Ws();
        if (!p.End)
        {
            throw new FormatException("Unexpected text after the JSON value.");
        }

        return value;
    }

    private sealed class Parser(string s)
    {
        private int _i;

        public bool End => _i >= s.Length;

        public void Ws()
        {
            while (_i < s.Length && (s[_i] == ' ' || s[_i] == '\t' || s[_i] == '\n' || s[_i] == '\r'))
            {
                _i++;
            }
        }

        public BzJsonValue Value()
        {
            Ws();
            if (End)
            {
                throw new FormatException("Unexpected end of JSON.");
            }

            switch (s[_i])
            {
                case '{':
                    return Obj();
                case '[':
                    return Arr();
                case '"':
                    return String(Str());
                case 't':
                    Expect("true");
                    return Bool(true);
                case 'f':
                    Expect("false");
                    return Bool(false);
                case 'n':
                    Expect("null");
                    return Null;
                default:
                    return Num();
            }
        }

        private void Expect(string word)
        {
            if (string.CompareOrdinal(s, _i, word, 0, word.Length) != 0)
            {
                throw new FormatException("Invalid JSON literal at " + _i.ToString(CultureInfo.InvariantCulture) + ".");
            }

            _i += word.Length;
        }

        private BzJsonValue Obj()
        {
            _i++;
            var props = new Dictionary<string, BzJsonValue>(StringComparer.Ordinal);
            Ws();
            if (s[_i] == '}')
            {
                _i++;
                return Object(props);
            }

            while (true)
            {
                Ws();
                var key = Str();
                Ws();
                if (s[_i] != ':')
                {
                    throw new FormatException("Expected ':' in JSON object.");
                }

                _i++;
                props[key] = Value();
                Ws();
                if (s[_i] == ',')
                {
                    _i++;
                    continue;
                }

                if (s[_i] == '}')
                {
                    _i++;
                    return Object(props);
                }

                throw new FormatException("Expected ',' or '}' in JSON object.");
            }
        }

        private BzJsonValue Arr()
        {
            _i++;
            var items = new List<BzJsonValue>();
            Ws();
            if (s[_i] == ']')
            {
                _i++;
                return Array(items);
            }

            while (true)
            {
                items.Add(Value());
                Ws();
                if (s[_i] == ',')
                {
                    _i++;
                    continue;
                }

                if (s[_i] == ']')
                {
                    _i++;
                    return Array(items);
                }

                throw new FormatException("Expected ',' or ']' in JSON array.");
            }
        }

        private string Str()
        {
            if (s[_i] != '"')
            {
                throw new FormatException("Expected a JSON string.");
            }

            _i++;
            var sb = new StringBuilder();
            while (s[_i] != '"')
            {
                var c = s[_i++];
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }

                var e = s[_i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        sb.Append((char)int.Parse(s.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        _i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }

            _i++;
            return sb.ToString();
        }

        private BzJsonValue Num()
        {
            var start = _i;
            while (_i < s.Length && "+-0123456789.eE".IndexOf(s[_i]) >= 0)
            {
                _i++;
            }

            if (start == _i)
            {
                throw new FormatException("Invalid JSON at " + start.ToString(CultureInfo.InvariantCulture) + ".");
            }

            return Number(double.Parse(s.Substring(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture));
        }
    }
}

public enum BzJsonKind
{
    Null,
    String,
    Number,
    Bool,
    Array,
    Object,
}

/// <summary>Writes JSON text. Used for the arguments handed to scripts.</summary>
public sealed class BzJsonWriter
{
    private readonly StringBuilder _sb = new();
    private readonly Stack<bool> _first = new();

    public BzJsonWriter BeginObject() => Open('{');

    public BzJsonWriter EndObject() => Close('}');

    public BzJsonWriter BeginArray() => Open('[');

    public BzJsonWriter EndArray() => Close(']');

    /// <summary>Writes a property name; the next call writes its value.</summary>
    public BzJsonWriter Name(string name)
    {
        Separator();
        WriteString(name);
        _sb.Append(':');
        _first.Push(true);   // the value that follows takes no comma
        _pendingValue = true;
        return this;
    }

    private bool _pendingValue;

    public BzJsonWriter String(string? value)
    {
        if (value is null)
        {
            return NullValue();
        }

        Separator();
        WriteString(value);
        return this;
    }

    public BzJsonWriter Number(double value)
    {
        Separator();
        _sb.Append(double.IsNaN(value) || double.IsInfinity(value) ? "null" : value.ToString("R", CultureInfo.InvariantCulture));
        return this;
    }

    public BzJsonWriter Bool(bool value)
    {
        Separator();
        _sb.Append(value ? "true" : "false");
        return this;
    }

    public BzJsonWriter NullValue()
    {
        Separator();
        _sb.Append("null");
        return this;
    }

    /// <summary>Writes already-encoded JSON as one value.</summary>
    public BzJsonWriter Raw(string json)
    {
        Separator();
        _sb.Append(json);
        return this;
    }

    public override string ToString() => _sb.ToString();

    private BzJsonWriter Open(char c)
    {
        Separator();
        _sb.Append(c);
        _first.Push(true);
        return this;
    }

    private BzJsonWriter Close(char c)
    {
        _first.Pop();
        _sb.Append(c);
        return this;
    }

    private void Separator()
    {
        if (_pendingValue)
        {
            _pendingValue = false;
            _first.Pop();
            return;
        }

        if (_first.Count == 0)
        {
            return;
        }

        if (_first.Peek())
        {
            _first.Pop();
            _first.Push(false);
        }
        else
        {
            _sb.Append(',');
        }
    }

    private void WriteString(string value)
    {
        _sb.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': _sb.Append("\\\""); break;
                case '\\': _sb.Append("\\\\"); break;
                case '\n': _sb.Append("\\n"); break;
                case '\r': _sb.Append("\\r"); break;
                case '\t': _sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        _sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        _sb.Append(c);
                    }

                    break;
            }
        }

        _sb.Append('"');
    }
}
