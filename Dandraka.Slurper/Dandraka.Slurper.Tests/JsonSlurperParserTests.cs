using System.Globalization;
using System.IO;
using System.Text;
using Xunit;

namespace Dandraka.Slurper.Tests;

public class JsonSlurperParserTests
{
    private readonly TestUtility utility = new TestUtility();

    [Fact]
    public void T01_ParseFile_ParseStream_ParseText_AreEquivalent()
    {
        var parser = new JsonSlurperParser();
        string text = utility.getFile("BookCatalog.json");

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        var results = new[]
        {
            parser.ParseText(text),
            parser.ParseFile(utility.getFileFullPath("BookCatalog.json")),
            parser.ParseStream(stream)
        };

        Assert.True(stream.CanRead, "ParseStream must leave the stream open");
        foreach (var catalog in results)
        {
            Assert.Equal(12, catalog.catalog.book.bookList.Count);
        }
    }

    [Fact]
    public void T02_ParseStream_HandlesUtf8Bom()
    {
        var bytes = new UTF8Encoding(true).GetPreamble();
        var json = Encoding.UTF8.GetBytes("{\"a\":\"\u00e9\"}");
        using var stream = new MemoryStream();
        stream.Write(bytes, 0, bytes.Length);
        stream.Write(json, 0, json.Length);
        stream.Position = 0;

        var result = new JsonSlurperParser().ParseStream(stream);

        Assert.Equal("\u00e9", (string)result.a);
    }

    [Fact]
    public void T03_StringArrayItems_HaveNoQuotes()
    {
        var result = new JsonSlurperParser().ParseText("{\"tags\":[\"a\",\"b\"]}");

        Assert.Equal("a", (string)result.tags.tagsList[0]);
        Assert.Equal("b", (string)result.tags.tagsList[1]);
    }

    [Fact]
    public void T04_NullAndMissingValues()
    {
        var result = new JsonSlurperParser().ParseText("{\"a\":null,\"b\":1,\"c\":{}}");

        Assert.Null(result.a.ToString());
        Assert.Null(result.c.ToString());
        Assert.Equal(1, (int)result.b);
    }

    [Fact]
    public void T05_RootArray_UsesListSuffix()
    {
        var parser = new JsonSlurperParser(new SlurperOptions { ListSuffix = "Items" });

        var result = parser.ParseText("[1,2]");

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(2, (int)result.Items[1]);
    }

    [Fact]
    public void T06_NameSanitizer_Custom()
    {
        var parser = new JsonSlurperParser(new SlurperOptions { NameSanitizer = n => n.Replace('-', '_') });

        var result = parser.ParseText("{\"first-name\":\"Joe\"}");

        Assert.Equal("Joe", (string)result.first_name);
    }

    [Fact]
    public void T07_Numbers_UseInvariantCulture()
    {
        var oldCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var result = new JsonSlurperParser().ParseText("{\"price\":44.95}");

            double d = result.price;
            decimal m = result.price;
            Assert.Equal(44.95, d);
            Assert.Equal(44.95m, m);
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
        }
    }

    [Fact]
    public void T08_Indexers_And_Enumeration()
    {
        var root = (ToStringExpandoObject)new JsonSlurperParser().ParseText("{\"a\":\"A\",\"b\":[1,2]}");

        Assert.Equal("A", root["a"].ToString());
        Assert.Equal("A", root[0].ToString());

        // "b" is a node holding the items, which are in turn named "b"
        var b = (ToStringExpandoObject)root["b"];
        var list = (System.Collections.Generic.List<ToStringExpandoObject>)b["bList"];
        Assert.Equal("2", list[1].ToString());
        Assert.Equal("2", b[1].ToString());
    }

    [Fact]
    public void T09_NodeNamedLikeInternalMember_StillAccessible()
    {
        var result = new JsonSlurperParser().ParseText("{\"Value\":\"v\"}");

        Assert.Equal("v", (string)result.Value);
    }
}
