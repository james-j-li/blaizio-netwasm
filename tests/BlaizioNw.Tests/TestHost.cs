using NetWasm.UI;
using NetWasm.UI.Testing;

namespace BlaizioNw.Tests;

internal static class TestHost
{
    public static TestRenderer Render(Component app, FakeScripts? scripts = null) =>
        TestRenderer.Render(app, new Services().Add<IBzScripts>(scripts ?? new FakeScripts()));
}
