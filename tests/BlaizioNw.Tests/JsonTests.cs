using BlaizioNw;

namespace BlaizioNw.Tests;

public class JsonTests
{
    [Fact]
    public void Arguments_mark_elements_and_callbacks_for_the_bridge()
    {
        var json = new BzArgs()
            .String("a\"b")
            .Number(8.5)
            .Bool(true)
            .Null()
            .Ref(new BzCallbacks((_, _) => { }))
            .Object(o => o.Name("side").String("bottom").Name("inline").Bool(true).Name("n").Number(0))
            .ToJson(i => 41 + i);

        Assert.Equal("[\"a\\\"b\",8.5,true,null,{\"$bzRef\":41},{\"side\":\"bottom\",\"inline\":true,\"n\":0}]", json);
    }

    [Fact]
    public void Nested_objects_and_arrays_write_their_commas()
    {
        var w = new BzJsonWriter().BeginObject()
            .Name("a").BeginArray().Number(1).Number(2).BeginObject().Name("x").String("y").EndObject().EndArray()
            .Name("b").BeginObject().EndObject()
            .EndObject();

        Assert.Equal("{\"a\":[1,2,{\"x\":\"y\"}],\"b\":{}}", w.ToString());
    }

    [Fact]
    public void A_callback_message_parses()
    {
        var v = BzJsonValue.Parse("{\"id\":3,\"call\":12,\"method\":\"OnPlaced\",\"args\":[\"top\",\"end\",-1.5e2,false,null,\"\\u00e9\\n\"]}");

        Assert.Equal(3, v["id"].AsInt());
        Assert.Equal("OnPlaced", v["method"].AsString());
        Assert.Equal("end", v["args"][1].AsString());
        Assert.Equal(-150, v["args"][2].AsNumber());
        Assert.False(v["args"][3].AsBool(true));
        Assert.Equal(BzJsonKind.Null, v["args"][4].Kind);
        Assert.Equal("é\n", v["args"][5].AsString());
        Assert.Equal(BzJsonKind.Null, v["missing"].Kind);
    }
}
