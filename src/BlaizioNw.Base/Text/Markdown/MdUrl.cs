using System;

namespace BlaizioNw;

/// <summary>
/// Which link targets Markdown may follow. Allowed: <c>http</c>, <c>https</c>, <c>mailto</c>, <c>tel</c>,
/// and a URL with no scheme (a relative path, <c>/page</c>, <c>?query</c>, <c>#anchor</c>). Anything
/// else (<c>javascript:</c>, <c>data:</c>, <c>vbscript:</c>, <c>file:</c>, an unknown scheme) is not,
/// and BzMarkdown renders such a link as its text.
/// </summary>
public static class MdUrl
{
    /// <summary>Whether <paramref name="url"/> is safe to put in an <c>href</c> or <c>src</c>.</summary>
    public static bool IsSafe(string? url)
    {
        if (url is null)
        {
            return false;
        }

        // Browsers drop control characters and whitespace inside a scheme ("java\tscript:"), so they
        // are dropped here before the scheme is read.
        var cleaned = new System.Text.StringBuilder(url.Length);
        foreach (var c in url)
        {
            if (c > ' ' && c != '\u007f')
            {
                cleaned.Append(c);
            }
        }

        var u = cleaned.ToString();
        if (u.Length == 0)
        {
            return url.Length == 0;
        }

        var scheme = Scheme(u);
        if (scheme is null)
        {
            // "//host/path" is protocol-relative: http or https, so fine.
            return true;
        }

        return scheme is "http" or "https" or "mailto" or "tel";
    }

    /// <summary>Whether <paramref name="url"/> leaves the site: it has a scheme, or starts with <c>//</c>.</summary>
    public static bool IsExternal(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        var scheme = Scheme(url!);
        return scheme is "http" or "https" || url!.StartsWith("//", StringComparison.Ordinal);
    }

    // The lower-cased scheme ("https"), or null for a URL without one. A scheme ends at the first ':'
    // that comes before any '/', '?' or '#'.
    private static string? Scheme(string u)
    {
        for (var i = 0; i < u.Length; i++)
        {
            var c = u[i];
            if (c == ':')
            {
                return i == 0 ? "" : u.Substring(0, i).ToLowerInvariant();
            }

            if (c is '/' or '?' or '#')
            {
                return null;
            }

            var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (i > 0 && ((c >= '0' && c <= '9') || c is '+' or '-' or '.'));
            if (!ok)
            {
                // Not a scheme character: a relative path such as "a b:c" is still treated as a scheme
                // attempt, to be safe.
                return u.IndexOf(':') >= 0 && u.IndexOf(':') < IndexOfAny(u, '/', '?', '#') ? "?" : null;
            }
        }

        return null;
    }

    private static int IndexOfAny(string s, char a, char b, char c)
    {
        var i = s.IndexOfAny([a, b, c]);
        return i < 0 ? int.MaxValue : i;
    }
}
