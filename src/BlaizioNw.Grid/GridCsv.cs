using System;
using System.Collections.Generic;
using System.Text;

namespace BlaizioNw.Grid;

public sealed partial class GridModel<TRow>
{
    /// <summary>
    /// The filtered, sorted rows as CSV (RFC 4180: fields with the separator, a quote or a line break
    /// are quoted, quotes doubled, lines end with CRLF). Group rows are left out.
    /// </summary>
    public string ToCsv(GridCsvOptions? o = null)
    {
        var sb = new StringBuilder();
        WriteCsv(o ?? new GridCsvOptions(), chunk => sb.Append(chunk));
        return sb.ToString();
    }

    /// <summary>Downloads <see cref="ToCsv"/> as a file (in chunks, so a million rows never make one string).</summary>
    public void ExportCsv(string fileName, GridCsvOptions? o = null)
    {
        if (_surface is not { } s)
        {
            return;
        }

        s.DownloadBegin(fileName, "text/csv;charset=utf-8");
        WriteCsv(o ?? new GridCsvOptions(), s.DownloadChunk);
        s.DownloadEnd();
    }

    private void WriteCsv(GridCsvOptions o, Action<string> write)
    {
        var cols = new List<GridColumn<TRow>>();
        if (o.AllColumns)
        {
            cols.AddRange(_columns);
        }
        else
        {
            cols.AddRange(_visible.Peek());
        }

        var sb = new StringBuilder(64 * 1024);
        if (o.Headers)
        {
            for (var k = 0; k < cols.Count; k++)
            {
                if (k > 0)
                {
                    sb.Append(o.Separator);
                }

                Field(sb, cols[k].Title, o.Separator);
            }

            sb.Append("\r\n");
        }

        var leaves = _leaves.Value;
        for (var r = 0; r < leaves.Count; r++)
        {
            var src = leaves.Order[r];
            for (var k = 0; k < cols.Count; k++)
            {
                if (k > 0)
                {
                    sb.Append(o.Separator);
                }

                var c = cols[k];
                if (o.RawValues && c.Number is { } num && (c.IsNumeric || c.Text is null) && o.Separator != '.' && o.Separator != '-')
                {
                    // Numbers need no quoting: written straight into the buffer.
                    GridFormat.AppendRaw(sb, num(Source[src]));
                }
                else if (o.RawValues && c.Date is { } date && c.Text is null)
                {
                    GridFormat.AppendRawDate(sb, date(Source[src]));
                }
                else
                {
                    Field(sb, o.RawValues ? RawText(src, c) : GetText(src, c), o.Separator);
                }
            }

            sb.Append("\r\n");
            if (sb.Length > 60 * 1024)
            {
                write(sb.ToString());
                sb.Clear();
            }
        }

        if (sb.Length > 0)
        {
            write(sb.ToString());
        }
    }

    internal static void Field(StringBuilder sb, string value, char sep)
    {
        if (value.AsSpan().IndexOfAny(sep, '"', '\n') < 0 && value.IndexOf('\r') < 0)
        {
            sb.Append(value);
            return;
        }

        sb.Append('"');
        foreach (var ch in value)
        {
            if (ch == '"')
            {
                sb.Append('"');
            }

            sb.Append(ch);
        }

        sb.Append('"');
    }

    /// <summary>
    /// A range as tab-separated text, as spreadsheets paste it: the shown text, tabs and line breaks
    /// inside a value replaced by spaces, lines ending with CRLF. A group row writes its key and count.
    /// </summary>
    public string CopyText(GridRange range, bool headers = false)
    {
        var cols = _visible.Peek();
        var sb = new StringBuilder();
        var c1 = Math.Min(cols.Count - 1, range.Col1);
        var r1 = Math.Min(RowCount - 1, range.Row1);
        if (headers)
        {
            for (var k = range.Col0; k <= c1; k++)
            {
                if (k > range.Col0)
                {
                    sb.Append('\t');
                }

                Cell(sb, cols[k].Title);
            }

            sb.Append("\r\n");
        }

        for (var r = Math.Max(0, range.Row0); r <= r1; r++)
        {
            var v = RowAt(r);
            for (var k = range.Col0; k <= c1; k++)
            {
                if (k > range.Col0)
                {
                    sb.Append('\t');
                }

                if (v.SourceIndex >= 0)
                {
                    Cell(sb, GetText(v.SourceIndex, cols[k]));
                }
                else if (k == range.Col0 && GroupAt(r) is { } g)
                {
                    Cell(sb, (g.Key.Length == 0 ? "(blank)" : g.Key) + " (" + g.LeafCount.ToString(Inv) + ")");
                }
            }

            sb.Append("\r\n");
        }

        return sb.ToString();
    }

    private static void Cell(StringBuilder sb, string value)
    {
        foreach (var ch in value)
        {
            sb.Append(ch is '\t' or '\n' or '\r' ? ' ' : ch);
        }
    }

    /// <summary>Copies the range (or the active cell) to the clipboard.</summary>
    public void CopySelection()
    {
        var text = SelectionText();
        if (text is not null)
        {
            LastCopied = text;
            _surface?.Copy(text);
        }
    }

    /// <summary>What <see cref="CopySelection"/> would copy, or null when nothing is selected.</summary>
    internal string? SelectionText()
    {
        if (Selection.Range.Peek() is { } range)
        {
            return CopyText(range);
        }

        if (Selection.Active.Peek() is { Row: >= 0 } a)
        {
            var text = CopyText(new GridRange(a.Row, a.Col, a.Row, a.Col));
            return text.EndsWith("\r\n", StringComparison.Ordinal) ? text.Substring(0, text.Length - 2) : text;
        }

        return null;
    }

    /// <summary>The text last copied (for tests and for a host without a clipboard).</summary>
    internal string? LastCopied { get; private set; }

    // ---- the selection's view of the model --------------------------------------------------------

    private bool[]? _inView;
    private GridLeaves? _inViewOf;

    private bool InViewCore(int source)
    {
        var l = _leaves.Value;
        if (!ReferenceEquals(_inViewOf, l) || _inView is null || _inView.Length != Source.Count)
        {
            _inView = new bool[Source.Count];
            for (var i = 0; i < l.Count; i++)
            {
                _inView[l.Order[i]] = true;
            }

            _inViewOf = l;
        }

        return source >= 0 && source < _inView.Length && _inView[source];
    }

    private sealed class SelectionHost(GridModel<TRow> m) : ISelectionHost
    {
        public int RowCount => m.RowCount;

        public ReadOnlySpan<int> Leaves => m.ViewSourceIndexes;

        public int SourceAt(int displayRow) => m.RowAt(displayRow).SourceIndex;

        public bool InView(int sourceIndex) => m.InViewCore(sourceIndex);
    }
}
