using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Dandraka.Slurper.Tests;

public class JsonLinesSlurperParserTests
{
    private const string ThreeLines = "{\"name\":\"a\",\"n\":1}\n{\"name\":\"b\",\"n\":2}\n{\"name\":\"c\",\"n\":3}\n";

    [Fact]
    public void T01_ParseText_ReturnsRootWithList()
    {
        var result = new JsonLinesSlurperParser().ParseText(ThreeLines);

        Assert.Equal(3, result.List.Count);
        Assert.Equal("a", (string)result.List[0].name);
        Assert.Equal(3, (int)result.List[2].n);
    }

    [Fact]
    public void T02_BlankAndInvalidLines_AreSkipped()
    {
        string text = "{\"n\":1}\r\n\r\n   \r\nnot json\r\n{\"n\":2\r\n{\"n\":3}";

        var result = new JsonLinesSlurperParser().ParseText(text);

        Assert.Equal(2, result.List.Count);
        Assert.Equal(1, (int)result.List[0].n);
        Assert.Equal(3, (int)result.List[1].n);
    }

    [Fact]
    public void T03_SingleLineAndEmptyText_StillProduceAList()
    {
        var parser = new JsonLinesSlurperParser();

        Assert.Equal(1, parser.ParseText("{\"n\":1}").List.Count);
        Assert.Equal(0, parser.ParseText("").List.Count);
    }

    [Fact]
    public void T04_ListSuffix_IsUsedForTheListName()
    {
        var parser = new JsonLinesSlurperParser(new SlurperOptions { ListSuffix = "Rows" });

        var result = parser.ParseText(ThreeLines);

        Assert.Equal(3, result.Rows.Count);
    }

    [Fact]
    public void T05_NestedStructures_FollowJsonSlurperRules()
    {
        var result = new JsonLinesSlurperParser().ParseText("{\"a\":{\"tags\":[\"x\",\"y\"]}}\n");

        Assert.Equal("y", (string)result.List[0].a.tags.tagsList[1]);
    }

    [Fact]
    public void T06_ParseStream_And_ParseFile()
    {
        var parser = new JsonLinesSlurperParser();
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, ThreeLines, new UTF8Encoding(true));

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ThreeLines));
            Assert.Equal(3, parser.ParseStream(stream).List.Count);
            Assert.True(stream.CanRead, "ParseStream must leave the stream open");

            Assert.Equal("b", (string)parser.ParseFile(path).List[1].name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void T07_MissingFile_ThrowsImmediately()
    {
        var parser = new JsonLinesSlurperParser();

        Assert.Throws<FileNotFoundException>(() => parser.ParseFile("does-not-exist.jsonl"));
        Assert.Throws<FileNotFoundException>(() => parser.EnumerateFile("does-not-exist.jsonl"));
        Assert.Throws<FileNotFoundException>(() => parser.EnumerateFileAsync("does-not-exist.jsonl"));
    }

    [Fact]
    public void T08_EnumerateStream_IsLazy()
    {
        var text = string.Concat(Enumerable.Range(0, 20000).Select(i => $"{{\"n\":{i}}}\n"));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        var first = new JsonLinesSlurperParser().EnumerateStream(stream).First();

        Assert.Equal(0, (int)first["n"]);
        Assert.True(stream.Position < stream.Length / 2, "only a small part of the stream should have been read");
    }

    [Fact]
    public void T09_EnumerateFile_And_EnumerateText()
    {
        var parser = new JsonLinesSlurperParser();
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, ThreeLines);

            Assert.Equal(new[] { 1, 2, 3 }, parser.EnumerateFile(path).Select(n => (int)n["n"]).ToArray());
            Assert.Equal(new[] { 1, 2, 3 }, parser.EnumerateText(ThreeLines).Select(n => (int)n["n"]).ToArray());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task T10_EnumerateAsync_StreamAndFile()
    {
        var parser = new JsonLinesSlurperParser();
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, ThreeLines);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ThreeLines));

            var fromStream = new List<int>();
            await foreach (var node in parser.EnumerateStreamAsync(stream))
            {
                fromStream.Add((int)node["n"]);
            }

            var fromFile = new List<int>();
            await foreach (var node in parser.EnumerateFileAsync(path))
            {
                fromFile.Add((int)node["n"]);
            }

            Assert.Equal(new[] { 1, 2, 3 }, fromStream);
            Assert.Equal(new[] { 1, 2, 3 }, fromFile);
            Assert.True(stream.CanRead, "EnumerateStreamAsync must leave the stream open");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task T11_EnumerateAsync_HonorsCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ThreeLines));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var node in new JsonLinesSlurperParser().EnumerateStreamAsync(stream, cts.Token))
            {
            }
        });
    }
}
