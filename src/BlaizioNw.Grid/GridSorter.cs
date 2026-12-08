using System;
using System.Collections.Generic;

namespace BlaizioNw.Grid;

/// <summary>
/// Stable sorts of an index array by one key, the building block of a multi-column sort (applied from
/// the last key to the first). Numbers: LSD radix on the double's bits, O(n). Dictionary text:
/// counting sort by the rank of each distinct value, O(n + d log d). Other text: radix on the first
/// four folded characters, then a comparison sort inside each run of equal prefixes.
/// Empty values (NaN, "") sort last in both directions.
/// </summary>
internal static class GridSorter
{
    /// <summary>The order-preserving 64-bit key of a double; NaN maps to the largest key.</summary>
    public static ulong NumberKey(double v, bool descending)
    {
        if (double.IsNaN(v))
        {
            return ulong.MaxValue;
        }

        if (v == 0)
        {
            v = 0; // -0 and 0 are equal
        }

        var bits = (ulong)BitConverter.DoubleToInt64Bits(v);
        var k = (bits & 0x8000000000000000UL) != 0 ? ~bits : bits ^ 0x8000000000000000UL;
        return descending ? ~k : k;
    }

    /// <summary>Sorts <paramref name="order"/> stably by <paramref name="values"/>[order[i]].</summary>
    public static void ByNumber(int[] order, int n, double[] values, bool descending)
    {
        var keys = new ulong[n];
        for (var i = 0; i < n; i++)
        {
            keys[i] = NumberKey(values[order[i]], descending);
        }

        Radix(keys, order, n);
    }

    /// <summary>Sorts by dictionary codes, given each code's rank (already reversed for descending).</summary>
    public static void ByRank(int[] order, int n, ushort[] codes, int[] rank, int ranks)
    {
        var count = new int[ranks + 1];
        for (var i = 0; i < n; i++)
        {
            count[rank[codes[order[i]]] + 1]++;
        }

        for (var r = 0; r < ranks; r++)
        {
            count[r + 1] += count[r];
        }

        var tmp = new int[n];
        for (var i = 0; i < n; i++)
        {
            var o = order[i];
            tmp[count[rank[codes[o]]]++] = o;
        }

        Array.Copy(tmp, order, n);
    }

    /// <summary>Ranks of distinct values by <see cref="GridFormat.CompareText"/>; empty last.</summary>
    public static int[] Ranks(string[] values, int distinct, bool descending)
    {
        var codes = new int[distinct];
        for (var i = 0; i < distinct; i++)
        {
            codes[i] = i;
        }

        Array.Sort(codes, (a, b) =>
        {
            var ea = values[a].Length == 0;
            var eb = values[b].Length == 0;
            if (ea || eb)
            {
                return ea == eb ? 0 : ea ? 1 : -1;
            }

            var c = GridFormat.CompareText(values[a], values[b]);
            return descending ? -c : c;
        });
        // Values that compare equal (Tech and tech) share a rank, so the next key decides between them.
        var rank = new int[distinct];
        var at = 0;
        for (var r = 0; r < distinct; r++)
        {
            if (r > 0 && GridFormat.CompareText(values[codes[r - 1]], values[codes[r]]) != 0)
            {
                at = r;
            }

            rank[codes[r]] = at;
        }

        return rank;
    }

    /// <summary>Sorts by arbitrary text: a radix pass on 4-character prefixes, then each tie run by the full text.</summary>
    public static void ByText(int[] order, int n, string?[] texts, bool descending)
    {
        var keys = new ulong[n];
        for (var i = 0; i < n; i++)
        {
            keys[i] = Prefix(texts[order[i]], descending);
        }

        Radix(keys, order, n);

        // Runs of equal prefixes: the strings may still differ after four characters.
        var i0 = 0;
        Comparison<int>? cmp = null;
        int[]? pos = null;
        while (i0 < n)
        {
            var i1 = i0 + 1;
            while (i1 < n && keys[i1] == keys[i0])
            {
                i1++;
            }

            if (i1 - i0 > 1 && keys[i0] != ulong.MaxValue && NeedsRefine(texts, order, i0, i1))
            {
                // Stable: break ties on the position in the run.
                var len = i1 - i0;
                if (pos is null || pos.Length < len)
                {
                    pos = new int[Math.Max(len, 64)];
                }

                var run = new int[len];
                Array.Copy(order, i0, run, 0, len);
                for (var k = 0; k < len; k++)
                {
                    pos[k] = k;
                }

                var p = pos;
                cmp = (a, b) =>
                {
                    var c = GridFormat.CompareText(texts[run[a]], texts[run[b]]);
                    if (descending)
                    {
                        c = -c;
                    }

                    return c != 0 ? c : a.CompareTo(b);
                };
                Array.Sort(p, 0, len, Comparer<int>.Create(cmp));
                for (var k = 0; k < len; k++)
                {
                    order[i0 + k] = run[p[k]];
                }
            }

            i0 = i1;
        }
    }

    private static bool NeedsRefine(string?[] texts, int[] order, int i0, int i1)
    {
        for (var i = i0; i < i1; i++)
        {
            if ((texts[order[i]]?.Length ?? 0) > 4)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The first four folded characters as a key (shorter strings first); empty is the largest key.</summary>
    public static ulong Prefix(string? s, bool descending)
    {
        if (string.IsNullOrEmpty(s))
        {
            return ulong.MaxValue;
        }

        ulong k = 0;
        for (var i = 0; i < 4; i++)
        {
            k <<= 16;
            if (i < s!.Length)
            {
                // +1 so that a missing character sorts before any present one ("ab" < "ab\0").
                k |= (uint)Math.Min(0xFFFE, GridFormat.Lower(s[i]) + 1);
            }
        }

        return descending ? ~k - 1 : k; // keeps MaxValue for empty in both directions
    }

    /// <summary>LSD radix sort of (key, index) pairs by 16-bit digits, skipping digits that are all equal.</summary>
    public static void Radix(ulong[] keys, int[] order, int n)
    {
        if (n < 2)
        {
            return;
        }

        var counts = new int[4 * 65536];
        for (var i = 0; i < n; i++)
        {
            var k = keys[i];
            counts[(int)(k & 0xFFFF)]++;
            counts[65536 + (int)((k >> 16) & 0xFFFF)]++;
            counts[131072 + (int)((k >> 32) & 0xFFFF)]++;
            counts[196608 + (int)(k >> 48)]++;
        }

        ulong[]? keys2 = null;
        int[]? order2 = null;
        var srcK = keys;
        var srcO = order;
        for (var d = 0; d < 4; d++)
        {
            var off = d * 65536;
            var shift = d * 16;
            var digit = (int)((keys[0] >> shift) & 0xFFFF);
            if (counts[off + digit] == n)
            {
                continue; // every key has this digit
            }

            keys2 ??= new ulong[n];
            order2 ??= new int[n];
            var dstK = ReferenceEquals(srcK, keys) ? keys2 : keys;
            var dstO = ReferenceEquals(srcO, order) ? order2 : order;
            var sum = 0;
            for (var b = 0; b < 65536; b++)
            {
                var c = counts[off + b];
                counts[off + b] = sum;
                sum += c;
            }

            for (var i = 0; i < n; i++)
            {
                var k = srcK[i];
                var at = counts[off + (int)((k >> shift) & 0xFFFF)]++;
                dstK[at] = k;
                dstO[at] = srcO[i];
            }

            srcK = dstK;
            srcO = dstO;
        }

        if (!ReferenceEquals(srcO, order))
        {
            Array.Copy(srcO, order, n);
            Array.Copy(srcK, keys, n);
        }
    }
}
