using System.Linq;

namespace BlaizioNw.Ui;

/// <summary>
/// Joins class fragments. Upstream's <c>Tw.Merge</c> also resolves conflicting Tailwind utilities
/// (tailwind-merge), so a caller's <c>class="rounded-none"</c> beats the component's
/// <c>rounded-md</c>. Here the stylesheet is precompiled and holds only the utilities the components
/// use, so a caller restyles with their own CSS (linked after blaizio.css) or the CSS variables,
/// and a caller's class is appended last for selectors to target.
/// </summary>
public static class Tw
{
    public static string Merge(params string?[] classes) =>
        string.Join(" ", classes.Where(c => !string.IsNullOrWhiteSpace(c)));
}
