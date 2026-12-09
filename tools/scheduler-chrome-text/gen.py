import os,sys
keys=[l.rstrip('\n') for l in open('/tmp/gen/keys.txt',encoding='utf-8') if l.strip()]
names=[k.split(' = ',1)[0] for k in keys]
langs=[('en','English'),('de','German'),('fr','French'),('es','Spanish'),('it','Italian'),('pt','Portuguese'),('nl','Dutch'),('sv','Swedish'),('zh-Hans','Chinese, Simplified'),('ja','Japanese'),('ar','Arabic')]
out=[]
out.append('''using System;
using System.Collections.Generic;

// The unit tests compile this file on their own (no scheduler types in it), under a namespace of their own, as
// SchedulerFormat.cs.
#if BLAIZIONW_SCHEDULER_FORMAT_TESTS
namespace BlaizioNw.Tests.SchedulerChrome;
#else
namespace BlaizioNw.Scheduler;
#endif

/// <summary>
/// The scheduler chrome's own words (its buttons, labels, hints and toasts), by key. Each is looked up in the language of the
/// timeline's locale (<c>timeline.Locale.Name</c>) through <see cref="SchedulerChromeText"/>.
/// </summary>
public enum ChromeText
{''')
for n in names:
    out.append('    '+n+',')
out.append('}')
out.append('''
/// <summary>
/// The chrome's words in eleven languages, the timeline's own: English, German, French, Spanish, Italian, Portuguese, Dutch,
/// Swedish, Chinese (Simplified), Japanese and Arabic. A language is found by the locale's name ("de", "zh-Hans"), else by
/// its first part ("de-CH" reads German); a word a language lacks reads in English. A host changes any word with
/// <see cref="Set"/> (or adds a language of its own, word by word).
/// </summary>
/// <example><code>SchedulerChromeText.Set("de", ChromeText.Unplanned, "Offene Aufträge");</code></example>
public static class SchedulerChromeText
{
    /// <summary>The languages shipped, by the names of the timeline's locales.</summary>
    public static IReadOnlyList<string> Languages { get; } = ["en", "de", "fr", "es", "it", "pt", "nl", "sv", "zh-Hans", "ja", "ar"];

    // Every key's name, in the enum's order (no reflection: the tables below are read against this).
    internal static readonly string[] Names =
    [''')
line='        '
for n in names:
    piece='"'+n+'", '
    if len(line)+len(piece)>124:
        out.append(line.rstrip())
        line='        '
    line+=piece
out.append(line.rstrip())
out.append('''    ];

    private static readonly Dictionary<string, string[]> Tables = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Dictionary<int, string>> Overrides = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, int>? _index;

    /// <summary>The word for <paramref name="key"/> in <paramref name="language"/> (a host's own first, then the table, then English).</summary>
    public static string Get(string? language, ChromeText key)
    {
        var lang = Resolve(language);
        if (Overrides.Count > 0 && (Overrides.TryGetValue(lang, out var own) || (language is not null && Overrides.TryGetValue(language, out own))) && own.TryGetValue((int)key, out var word))
        {
            return word;
        }

        var table = TableOf(lang);
        var i = (int)key;
        return table is not null && (uint)i < (uint)table.Length && table[i] is { Length: > 0 } t ? t : TableOf("en")![i];
    }

    /// <summary>The word with {0}, {1} and {2} filled in.</summary>
    public static string Format(string? language, ChromeText key, string a, string b = "", string c = "") =>
        Get(language, key).Replace("{0}", a).Replace("{1}", b).Replace("{2}", c);

    /// <summary>Changes one word in one language (a language of the host's own is fine: the rest of it reads in English).</summary>
    public static void Set(string language, ChromeText key, string text)
    {
        if (!Overrides.TryGetValue(language, out var own))
        {
            Overrides[language] = own = new Dictionary<int, string>();
        }

        own[(int)key] = text;
    }

    /// <summary>The keys a shipped language has a word for (for its completeness check).</summary>
    public static IReadOnlyList<string> KeysIn(string language)
    {
        var table = TableOf(language);
        var keys = new List<string>();
        if (table is not null)
        {
            for (var i = 0; i < table.Length; i++)
            {
                if (table[i] is { Length: > 0 })
                {
                    keys.Add(Names[i]);
                }
            }
        }

        return keys;
    }

    /// <summary>Lines of a table that name no key (a typo), for the completeness check.</summary>
    public static IReadOnlyList<string> UnknownIn(string language)
    {
        var unknown = new List<string>();
        if (Source(language) is { } text)
        {
            foreach (var line in text.Split('\\n'))
            {
                var at = line.IndexOf(" = ", StringComparison.Ordinal);
                if (line.Trim().Length > 0 && (at < 0 || !Index().ContainsKey(line[..at].Trim())))
                {
                    unknown.Add(line.Trim());
                }
            }
        }

        return unknown;
    }

    // "de-CH" reads as "de"; a language with neither its own table nor overrides reads in English.
    private static string Resolve(string? language)
    {
        if (string.IsNullOrEmpty(language))
        {
            return "en";
        }

        if (Source(language) is not null || Overrides.ContainsKey(language))
        {
            return language;
        }

        var dash = language.IndexOf('-');
        return dash > 0 && Source(language[..dash]) is not null ? language[..dash] : language;
    }

    private static Dictionary<string, int> Index()
    {
        if (_index is null)
        {
            _index = new Dictionary<string, int>(Names.Length, StringComparer.Ordinal);
            for (var i = 0; i < Names.Length; i++)
            {
                _index[Names[i]] = i;
            }
        }

        return _index;
    }

    private static string[]? TableOf(string language)
    {
        if (Tables.TryGetValue(language, out var table))
        {
            return table;
        }

        if (Source(language) is not { } text)
        {
            return null;
        }

        table = new string[Names.Length];
        var index = Index();
        foreach (var raw in text.Split('\\n'))
        {
            var line = raw.TrimEnd('\\r');
            var at = line.IndexOf(" = ", StringComparison.Ordinal);
            if (at > 0 && index.TryGetValue(line[..at].Trim(), out var i))
            {
                table[i] = line[(at + 3)..];
            }
        }

        Tables[language] = table;
        return table;
    }

    private static string? Source(string language) => language switch
    {''')
for code,name in langs:
    out.append('        "%s" => %s,' % (code, 'English' if code=='en' else code.replace('-','').replace('zhHans','ChineseSimplified').capitalize() if False else {'en':'English','de':'German','fr':'French','es':'Spanish','it':'Italian','pt':'Portuguese','nl':'Dutch','sv':'Swedish','zh-Hans':'ChineseSimplified','ja':'Japanese','ar':'Arabic'}[code]))
out.append('''        _ => null,
    };
''')
for code,name in langs:
    var={'en':'English','de':'German','fr':'French','es':'Spanish','it':'Italian','pt':'Portuguese','nl':'Dutch','sv':'Swedish','zh-Hans':'ChineseSimplified','ja':'Japanese','ar':'Arabic'}[code]
    path='/tmp/gen/%s.txt'%('keys' if code=='en' else code)
    lines=[l.rstrip('\n') for l in open(path,encoding='utf-8') if l.strip()] if os.path.exists(path) else []
    out.append('    // %s (%s).' % (name, code))
    if not lines:
        out.append('    private const string %s = "";' % var)
    else:
        out.append('    private const string %s = """' % var)
        for l in lines: out.append('        '+l)
        out.append('        """;')
    out.append('')
out[-1]='}'
open(sys.argv[1],'w',encoding='utf-8').write('\n'.join(out)+'\n')
