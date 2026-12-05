using System;
using System.Threading.Tasks;

namespace BlaizioNw;

/// <summary>
/// The browser's EyeDropper API (pick any pixel on screen), which only desktop Chromium has.
/// <see cref="IBzScripts"/> cannot return a value, so BlaizioNw.Browser fills these in when it
/// loads (through ts/colorArea.ts's <c>supportsEyeDropper</c> / <c>openEyeDropper</c>); elsewhere
/// (tests, other hosts) the dropper is unsupported. Tests may set them.
/// </summary>
public static class BzEyeDropper
{
    /// <summary>Whether the API exists in this browser.</summary>
    public static Func<bool>? IsSupported { get; set; }

    /// <summary>Opens the dropper: the picked color as <c>#rrggbb</c>, or <see langword="null"/> when dismissed.</summary>
    public static Func<Task<string?>>? Open { get; set; }

    /// <summary>Whether a dropper can be opened here.</summary>
    public static bool Supported => IsSupported is { } check && Open is not null && check();

    /// <summary>Opens the dropper; <see langword="null"/> when it was dismissed or is unsupported.</summary>
    public static Task<string?> OpenAsync() => Open is { } open ? open() : Task.FromResult<string?>(null);
}
