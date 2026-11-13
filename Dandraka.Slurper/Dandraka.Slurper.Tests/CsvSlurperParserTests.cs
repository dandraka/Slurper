using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Dandraka.Slurper.Tests;

public class CsvSlurperParserTests
{
    private const string Books = "id,title,price\nbk101,XML Guide,44.95\nbk102,Midnight Rain,5.95\n";

    [Fact]
    public void T01_Defaults_CommaAndHeader()
    {
        var parser = new CsvSlurperParser();

        var result = parser.ParseText(Books);

        Assert.Equal(',', parser.Delimiter);
        Assert.True(parser.HasHeader);
        Assert.Equal("Field", parser.FieldNamePrefix);
        Assert.Equal(2, result.List.Count);
        Assert.Equal("bk101", (string)result.List[0].id);
        Assert.Equal("Midnight Rain", (string)result.List[1].title);
        Assert.Equal(5.95m, (decimal)result.List[1].price);
    }

    [Fact]
    public void T02_CustomDelimiter_Tsv()
    {
        var result = new CsvSlurperParser('\t').ParseText("a\tb\n1\t2,5\n");

        Assert.Equal(1, (int)result.List[0].a);
        Assert.Equal("2,5", (string)result.List[0].b);
    }

    [Fact]
    public void T03_NoHeader_GeneratesFieldNames()
    {
        var result = new CsvSlurperParser(hasHeader: false).ParseText("x,y\nz,w\n");

        Assert.Equal(2, result.List.Count);
        Assert.Equal("x", (string)result.List[0].Field1);
        Assert.Equal("y", (string)result.List[0].Field2);
        Assert.Equal("w", (string)result.List[1].Field2);
    }

    [Fact]
    public void T04_NoHeader_CustomPrefix()
    {
        var result = new CsvSlurperParser(hasHeader: false, fieldNamePrefix: "Col").ParseText("x,y\n");

        Assert.Equal("y", (string)result.List[0].Col2);
    }

    [Fact]
    public void T05_Quoting()
    {
        string text = "a,b,c\n\"x,1\",\"say \"\"hi\"\"\",plain\n\"multi\nline\",\"\",end\n";

        var result = new CsvSlurperParser().ParseText(text);

        Assert.Equal("x,1", (string)result.List[0].a);
        Assert.Equal("say \"hi\"", (string)result.List[0].b);
        Assert.Equal("plain", (string)result.List[0].c);
        Assert.Equal("multi\nline", (string)result.List[1].a);
        Assert.Equal("", (string)result.List[1].b);
        Assert.Equal("end", (string)result.List[1].c);
    }

    [Fact]
    public void T06_CrLf_BlankLines_NoTrailingNewline()
    {
        var result = new CsvSlurperParser().ParseText("a,b\r\n\r\n1,2\r\n\r\n3,4");

        Assert.Equal(2, result.List.Count);
        Assert.Equal(3, (int)result.List[1].a);
        Assert.Equal(4, (int)result.List[1].b);
    }

    [Fact]
    public void T07_UnterminatedQuote_ReturnsWhatWasRead()
    {
        var result = new CsvSlurperParser().ParseText("a,b\n1,\"open");

        Assert.Equal(1, result.List.Count);
        Assert.Equal("open", (string)result.List[0].b);
    }

    [Fact]
    public void T08_RaggedRows()
    {
        var result = new CsvSlurperParser().ParseText("a,b\n1\n1,2,3\n");

        var shortRow = (ToStringExpandoObject)result.List[0];
        Assert.False(shortRow.Members.ContainsKey("b"));
        Assert.Equal("3", (string)result.List[1].Field3);
    }

    [Fact]
    public void T09_Header_TrimmedAndBlankNamesGenerated()
    {
        var result = new CsvSlurperParser().ParseText(" a , ,c\n1,2,3\n");

        Assert.Equal(1, (int)result.List[0].a);
        Assert.Equal(2, (int)result.List[0].Field2);
        Assert.Equal(3, (int)result.List[0].c);
    }

    [Fact]
    public void T10_DuplicateHeaderNames_BecomeAList()
    {
        var result = new CsvSlurperParser().ParseText("tag,tag\nx,y\n");

        Assert.Equal("y", (string)result.List[0].tagList[1]);
    }

    [Fact]
    public void T11_HeaderOnlyAndEmptyText_GiveAnEmptyList()
    {
        var parser = new CsvSlurperParser();

        Assert.Equal(0, parser.ParseText("a,b\n").List.Count);
        Assert.Equal(0, parser.ParseText("").List.Count);
    }

    [Fact]
    public void T12_Options_ListSuffixAndNameSanitizer()
    {
        var options = new SlurperOptions { ListSuffix = "Rows", NameSanitizer = n => n.Replace(' ', '_') };

        var result = new CsvSlurperParser(options: options).ParseText("first name\nJoe\n");

        Assert.Equal("Joe", (string)result.Rows[0].first_name);
    }

    [Fact]
    public void T13_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentException>(() => new CsvSlurperParser('"'));
        Assert.Throws<ArgumentException>(() => new CsvSlurperParser('\n'));
        Assert.Throws<ArgumentNullException>(() => new CsvSlurperParser(fieldNamePrefix: null));
    }

    [Fact]
    public void T14_ParseFile_ParseStream_Enumerate()
    {
        var parser = new CsvSlurperParser();
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, Books, new UTF8Encoding(true));
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Books));

            Assert.Equal(2, parser.ParseFile(path).List.Count);
            Assert.Equal(2, parser.ParseStream(stream).List.Count);
            Assert.True(stream.CanRead, "ParseStream must leave the stream open");

            Assert.Equal(new[] { "bk101", "bk102" }, parser.EnumerateFile(path).Select(n => n["id"].ToString()).ToArray());
            Assert.Equal(new[] { "bk101", "bk102" }, parser.EnumerateText(Books).Select(n => n["id"].ToString()).ToArray());
            Assert.Throws<FileNotFoundException>(() => parser.EnumerateFile("does-not-exist.csv"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T15_EnumerateStream_IsLazy()
    {
        var text = "n\n" + string.Concat(Enumerable.Range(0, 20000).Select(i => $"{i}\n"));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        var first = new CsvSlurperParser().EnumerateStream(stream).First();

        Assert.Equal(0, (int)first["n"]);
        Assert.True(stream.Position < stream.Length / 2, "only a small part of the stream should have been read");
    }

    [Fact]
    public async Task T16_EnumerateAsync_And_Cancellation()
    {
        var parser = new CsvSlurperParser();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Books));

        var ids = new List<string>();
        await foreach (var node in parser.EnumerateStreamAsync(stream))
        {
            ids.Add(node["id"].ToString());
        }
        Assert.Equal(new[] { "bk101", "bk102" }, ids);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        using var stream2 = new MemoryStream(Encoding.UTF8.GetBytes(Books));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var node in parser.EnumerateStreamAsync(stream2, cts.Token))
            {
            }
        });
    }

    [Fact]
    public void T17_UsableThroughBaseClass()
    {
        BaseSlurper slurper = new CsvSlurperParser();

        var result = slurper.ParseText(Books);

        Assert.Equal(2, result.List.Count);
    }
}
