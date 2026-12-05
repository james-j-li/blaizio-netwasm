using BlaizioNw;
using NetWasm.UI;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class ScriptResultsTests
{
    private sealed class SilentScripts : IBzScripts
    {
        public IBzScriptHandle Create(string module, string function, BzArgs args) => new SilentHandle();

        public void Call(string module, string function, BzArgs args)
        {
        }
    }

    private sealed class SilentHandle : IBzScriptHandle
    {
        public void Invoke(string method, BzArgs? args = null)
        {
        }

        public void Dispose()
        {
        }
    }

    [Fact]
    public async Task Scripts_that_cannot_answer_resolve_null_at_once()
    {
        var none = BzScripts.None.CallAsync("hotkeys", "getPlatform", new BzArgs());
        Assert.True(none.IsCompleted);
        Assert.Equal(BzJsonKind.Null, (await none).Kind);

        var silent = new SilentScripts();
        Assert.Equal(BzJsonKind.Null, (await silent.CallAsync("m", "f", new BzArgs())).Kind);
        var handle = silent.Create("m", "f", new BzArgs());
        Assert.Equal(BzJsonKind.Null, (await handle.InvokeAsync("read")).Kind);
    }

    [Fact]
    public async Task A_call_resolves_with_what_the_script_returned()
    {
        var scripts = new FakeScripts();
        scripts.Answer("hotkeys.getPlatform", "\"mac\"");
        Assert.Equal("mac", (await scripts.CallAsync("hotkeys", "getPlatform", new BzArgs())).AsString());

        var handle = (FakeScripts.Created)scripts.Create("m", "create", new BzArgs());
        handle.Answer("measure", "[1,2]");
        var answer = await ((IBzScriptHandle)handle).InvokeAsync("measure");
        Assert.Equal(2, answer[1].AsInt());
    }

    [Fact]
    public async Task A_held_answer_arrives_on_release()
    {
        var scripts = new FakeScripts { HoldAnswers = true };
        scripts.Answer("m.f", "7");
        var task = scripts.CallAsync("m", "f", new BzArgs());
        Assert.False(task.IsCompleted);
        scripts.Release();
        Assert.True(task.IsCompleted);
        Assert.Equal(7, (await task).AsInt());
    }

    private sealed class Lister : Component
    {
        public FakeScripts Scripts { get; set; } = null!;

        protected override Node Build()
        {
            var scripts = BzScripts.Current;
            var a = Div(Text("0"));
            var b = Div(Text("1"));
            var c = Div(Text("2"));
            var d = Div(Text("3"));
            OnMount(() => _ = scripts.CallAsync("m", "f", new BzArgs().ElementList([a, b, c, d]).Number(1)));
            return Div(a, b, c, d);
        }
    }

    [Fact]
    public void An_element_list_is_one_argument_of_any_length()
    {
        var scripts = new FakeScripts();
        string? json = null;
        int count = 0;
        scripts.Answer("m.f", args =>
        {
            json = args.ToJson();
            count = args.Elements.Count;
            return null;
        });
        using var r = TestHost.Render(new Lister { Scripts = scripts }, scripts);
        Assert.Equal(4, count);
        Assert.Equal("[[{\"$bzEl\":0},{\"$bzEl\":1},{\"$bzEl\":2},{\"$bzEl\":3}],1]", json);
    }
}
