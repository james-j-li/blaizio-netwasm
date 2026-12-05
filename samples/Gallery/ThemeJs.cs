using System.Runtime.InteropServices.JavaScript;

namespace Gallery;

internal static partial class ThemeJs
{
    [JSImport("globalThis.document.documentElement.classList.toggle")]
    private static partial bool Toggle(string name, bool force);

    public static void Set(bool dark) => Toggle("dark", dark);
}
