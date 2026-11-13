using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Xunit;

namespace Dandraka.Slurper.Tests;

public class XmlSlurperParserTests
{
    private readonly TestUtility utility = new TestUtility();

    [Fact]
    public void T01_ParseText_ElementsAndAttributes()
    {
        var book = new XmlSlurperParser().ParseText("<book id=\"bk101\"><title>XML Guide</title></book>");

        Assert.Equal("bk101", (string)book.id);
        Assert.Equal("XML Guide", (string)book.title);
    }

    [Fact]
    public void T02_ParseFile_ParseStream_ParseText_AreEquivalent()
    {
        var parser = new XmlSlurperParser();
        string text = utility.getFile("BookCatalog.xml");

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        var results = new[]
        {
            parser.ParseText(text),
            parser.ParseFile(utility.getFileFullPath("BookCatalog.xml")),
            parser.ParseStream(stream)
        };

        Assert.True(stream.CanRead, "ParseStream must leave the stream open");
        foreach (var catalog in results)
        {
            Assert.Equal(12, catalog.bookList.Count);
            Assert.Equal("bk112", (string)catalog.bookList[11].id);
        }
    }

    [Fact]
    public void T03_ParseFile_MissingFile_Throws()
    {
        Assert.Throws<FileNotFoundException>(() => new XmlSlurperParser().ParseFile("does-not-exist.xml"));
    }

    [Fact]
    public void T04_ListSuffix_IsPerInstance()
    {
        const string xml = "<r><item>1</item><item>2</item></r>";

        var defaultResult = new XmlSlurperParser().ParseText(xml);
        var customResult = new XmlSlurperParser(new XmlSlurperOptions { ListSuffix = "Array" }).ParseText(xml);

        Assert.Equal(2, defaultResult.itemList.Count);
        Assert.Equal(2, customResult.itemArray.Count);
        Assert.False(((ToStringExpandoObject)customResult).Members.ContainsKey("itemList"));
    }

    [Fact]
    public void T05_NameSanitizer_Default_RemovesNonAlphanumeric()
    {
        var result = new XmlSlurperParser().ParseText("<r><first-name>Joe</first-name></r>");

        Assert.Equal("Joe", (string)result.firstname);
    }

    [Fact]
    public void T06_NameSanitizer_Custom()
    {
        var options = new XmlSlurperOptions { NameSanitizer = n => n.Replace('-', '_') };
        var result = new XmlSlurperParser(options).ParseText("<r><first-name>Joe</first-name></r>");

        Assert.Equal("Joe", (string)result.first_name);
    }

    [Fact]
    public void T07_Dtd_DefaultIgnoresDoctype()
    {
        var result = new XmlSlurperParser().ParseText("<!DOCTYPE r [<!ELEMENT r ANY>]><r><a>1</a></r>");

        Assert.Equal(1, (int)result.a);
    }

    [Fact]
    public void T08_Dtd_ProhibitThrows()
    {
        var parser = new XmlSlurperParser(new XmlSlurperOptions { DtdProcessing = DtdProcessing.Prohibit });

        Assert.Throws<XmlException>(() => parser.ParseText("<!DOCTYPE r [<!ELEMENT r ANY>]><r><a>1</a></r>"));
    }

    [Fact]
    public void T09_Dtd_ParseExpandsInternalEntities()
    {
        var parser = new XmlSlurperParser(new XmlSlurperOptions { DtdProcessing = DtdProcessing.Parse });

        var result = parser.ParseText("<!DOCTYPE r [<!ENTITY x \"expanded\">]><r><a>&x;</a></r>");

        Assert.Equal("expanded", (string)result.a);
    }

    [Fact]
    public void T10_Dtd_ExternalEntitiesAreNeverResolved()
    {
        const string xml = "<!DOCTYPE r [<!ENTITY x SYSTEM \"file:///c:/windows/win.ini\">]><r><a>&x;</a></r>";

        // Ignore: the entity is not defined; Parse: it is defined but the resolver is null
        Assert.Throws<XmlException>(() => new XmlSlurperParser().ParseText(xml));

        var result = new XmlSlurperParser(new XmlSlurperOptions { DtdProcessing = DtdProcessing.Parse }).ParseText(xml);
        string a = result.a;
        Assert.True(string.IsNullOrEmpty(a));
    }

    [Fact]
    public void T11_Numbers_UseInvariantCulture()
    {
        var oldCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var result = new XmlSlurperParser().ParseText("<r><d>44.95</d><i>1234</i></r>");

            double d = result.d;
            decimal m = result.d;
            int i = result.i;
            Assert.Equal(44.95, d);
            Assert.Equal(44.95m, m);
            Assert.Equal(1234, i);
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
        }
    }

    [Fact]
    public void T12_CommentsAndProcessingInstructions_AreIgnored()
    {
        var result = new XmlSlurperParser().ParseText("<r><?pi data?><!--comment--><a>1</a></r>");

        Assert.Equal(1, (int)result.a);
        Assert.Single((IEnumerable<ToStringExpandoObject>)result);
    }

    [Fact]
    public void T13_NodeWithoutValue_ToStringIsNull()
    {
        var result = new XmlSlurperParser().ParseText("<r><a><b>1</b></a></r>");

        Assert.Null(result.a.ToString());
        Assert.Throws<ValueConversionException>(() => { int t = result.a; });
    }

    [Fact]
    public void T14_Indexers_And_Enumeration()
    {
        var root = (ToStringExpandoObject)new XmlSlurperParser().ParseText("<r a=\"A\"><b>B</b><c>1</c><c>2</c></r>");

        // elements come first, then attributes; list items are enumerated individually
        Assert.Equal(new[] { "B", "1", "2", "A" }, root.Select(n => n.ToString()).ToArray());

        Assert.Equal("B", root["b"].ToString());
        Assert.Equal("A", root["a"].ToString());
        Assert.Equal(2, ((List<ToStringExpandoObject>)root["cList"]).Count);

        Assert.Equal("B", root[0].ToString());
        Assert.Equal("2", root[2].ToString());
        Assert.Equal("A", root[3].ToString());

        Assert.Throws<KeyNotFoundException>(() => root["missing"]);
        Assert.Throws<ArgumentOutOfRangeException>(() => root[4]);
        Assert.Throws<ArgumentOutOfRangeException>(() => root[-1]);
    }

    [Fact]
    public void T15_Indexers_And_Enumeration_AsDynamic()
    {
        var root = new XmlSlurperParser().ParseText("<r><c>1</c><c>2</c><c>3</c></r>");

        var values = new List<int>();
        foreach (var child in root)
        {
            values.Add((int)child);
        }

        Assert.Equal(new[] { 1, 2, 3 }, values);
        Assert.Equal(2, (int)root[1]);
        Assert.Equal(3, (int)root["cList"][2]);
        Assert.Empty((IEnumerable<ToStringExpandoObject>)new XmlSlurperParser().ParseText("<r/>"));
    }

    [Fact]
    public void T16_NodeNamedLikeInternalMember_StillAccessible()
    {
        var result = new XmlSlurperParser().ParseText("<r><Value>v</Value><Members>m</Members></r>");

        Assert.Equal("v", (string)result.Value);
    }

    [Fact]
    public void T17_SlurpersCanBeUsedThroughBaseClass()
    {
        var slurpers = new BaseSlurper[] { new XmlSlurperParser(), new JsonSlurperParser() };
        var texts = new[] { "<r><a>1</a></r>", "{\"a\":1}" };

        for (int i = 0; i < slurpers.Length; i++)
        {
            var result = slurpers[i].ParseText(texts[i]);
            Assert.Equal(1, (int)result.a);
        }
    }
}
