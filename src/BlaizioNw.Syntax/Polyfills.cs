// Port of Blaizio.Syntax and Blaizio.Syntax.Languages. The sources are upstream's, in namespace
// BlaizioNw, with three changes: the BlaizioOptions.Syntax extension is gone (an app configures its
// SyntaxOptions with AddBlaizioSyntax, in BlaizioNw.Ui, and SyntaxOptions has a public constructor);
// the two packages are one assembly (each language is still its own lazily built property, so a
// trimmed publish keeps only the ones an app adds); and what netstandard2.1 lacks of net10.0 is
// filled in below. Upstream's implicit usings are written out here, so the scanners stay as they are.
global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Threading;

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}

namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property)]
    internal sealed class StringSyntaxAttribute(string syntax) : Attribute
    {
        public const string Regex = nameof(Regex);

        public string Syntax { get; } = syntax;
    }
}

namespace BlaizioNw
{
    // ArgumentNullException.ThrowIfNull and ArgumentException.ThrowIfNullOrWhiteSpace are .NET 6+.
    internal static class Guard
    {
        public static void NotNull(object? value, string? name = null)
        {
            if (value is null) throw new ArgumentNullException(name);
        }

        public static void NotEmpty(string? value, string? name = null)
        {
            if (value is null) throw new ArgumentNullException(name);
            if (value.Length == 0) throw new ArgumentException("The value cannot be empty.", name);
        }

        public static void NotBlank(string? value, string? name = null)
        {
            if (value is null) throw new ArgumentNullException(name);
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("The value cannot be empty or white space.", name);
        }
    }
}

namespace BlaizioNw
{
    // Dictionary/HashSet.AlternateLookup<ReadOnlySpan<char>> is .NET 9+: upstream looks words up by
    // span so a scan allocates nothing. Here a lookup makes the word a string first.
    internal readonly struct SpanLookup<TValue>(Dictionary<string, TValue> map)
    {
        public bool TryGetValue(ReadOnlySpan<char> key, out TValue value) => map.TryGetValue(key.ToString(), out value!);

        public bool ContainsKey(ReadOnlySpan<char> key) => map.ContainsKey(key.ToString());
    }

    internal readonly struct SpanSet(HashSet<string> set)
    {
        public bool Contains(ReadOnlySpan<char> key) => set.Contains(key.ToString());
    }

    internal static class PolyfillExtensions
    {
        public static SpanLookup<TValue> ToSpanLookup<TValue>(this Dictionary<string, TValue> map) => new(map);

        public static SpanSet ToSpanLookup(this HashSet<string> set) => new(set);

        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
        {
            key = pair.Key;
            value = pair.Value;
        }
    }
}

namespace BlaizioNw
{
    // CollectionsMarshal.AsSpan(list) is .NET 5+: upstream edits the top frame of a List<struct>
    // stack in place through it. This list hands out its elements by reference instead.
    internal sealed class RefList<T>
    {
        private T[] _items = new T[8];

        public int Count { get; private set; }

        public ref T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                return ref _items[index];
            }
        }

        public void Add(T item) => Insert(Count, item);

        public void Insert(int index, T item)
        {
            if ((uint)index > (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (Count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
            Array.Copy(_items, index, _items, index + 1, Count - index);
            _items[index] = item;
            Count++;
        }

        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            Count--;
            Array.Copy(_items, index + 1, _items, index, Count - index);
            _items[Count] = default!;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, Count);
            Count = 0;
        }

        public Enumerator GetEnumerator() => new(this);

        public struct Enumerator(RefList<T> list)
        {
            private int _index = -1;

            public readonly T Current => list._items[_index];

            public bool MoveNext() => ++_index < list.Count;
        }
    }

    // char.IsAsciiDigit and friends are .NET 7+.
    internal static class AsciiChar
    {
        public static bool IsAsciiDigit(char c) => c is >= '0' and <= '9';

        public static bool IsAsciiHexDigit(char c) => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';

        public static bool IsAsciiLetter(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';

        public static bool IsAsciiLetterOrDigit(char c) => IsAsciiLetter(c) || IsAsciiDigit(c);
    }
}
