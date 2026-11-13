using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Dandraka.Slurper;

/// <summary>
/// Base class for slurpers of record-oriented, text-based formats (e.g. JSON Lines, CSV), 
/// where a document is a sequence of records that can be processed one at a time.
/// <para>
/// <c>Parse*</c> methods return a root object with all records in a list property
/// (named after <see cref="SlurperOptions.ListSuffix"/>, default "List"); 
/// the list exists even if it is empty or has a single record.
/// </para>
/// <para>
/// <c>Enumerate*</c> methods return the records one by one, so large files can be processed with constant memory.
/// </para>
/// </summary>
public abstract class StreamingSlurper : BaseSlurper
{
    protected StreamingSlurper(SlurperOptions options) : base(options)
    {
    }

    public override dynamic ParseText(string text)
    {
        return BuildRoot(EnumerateText(text));
    }

    public override dynamic ParseStream(Stream stream)
    {
        return BuildRoot(EnumerateStream(stream));
    }

    public IEnumerable<ToStringExpandoObject> EnumerateText(string text)
    {
        if (text == null)
        {
            throw new ArgumentNullException(nameof(text));
        }
        return ReadAndDispose(new StringReader(text));
    }

    /// <summary>
    /// The stream is left open.
    /// </summary>
    public IEnumerable<ToStringExpandoObject> EnumerateStream(Stream stream)
    {
        return ReadAndDispose(CreateReader(stream));
    }

    public IEnumerable<ToStringExpandoObject> EnumerateFile(string path)
    {
        EnsureFileExists(path);
        return EnumerateFileCore(path);
    }

    /// <summary>
    /// The stream is left open.
    /// </summary>
    public IAsyncEnumerable<ToStringExpandoObject> EnumerateStreamAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        return ReadAndDisposeAsync(CreateReader(stream), cancellationToken);
    }

    public IAsyncEnumerable<ToStringExpandoObject> EnumerateFileAsync(string path, CancellationToken cancellationToken = default)
    {
        EnsureFileExists(path);
        return EnumerateFileAsyncCore(path, cancellationToken);
    }

    /// <summary>
    /// Reads the records of the document. The reader is disposed by the caller.
    /// </summary>
    protected abstract IEnumerable<ToStringExpandoObject> ReadNodes(TextReader reader);

    /// <summary>
    /// Reads the records of the document. The reader is disposed by the caller.
    /// </summary>
    protected abstract IAsyncEnumerable<ToStringExpandoObject> ReadNodesAsync(TextReader reader, CancellationToken cancellationToken);

    private IEnumerable<ToStringExpandoObject> EnumerateFileCore(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        foreach (var node in EnumerateStream(stream))
        {
            yield return node;
        }
    }

    private async IAsyncEnumerable<ToStringExpandoObject> EnumerateFileAsyncCore(
        string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
        await foreach (var node in EnumerateStreamAsync(stream, cancellationToken))
        {
            yield return node;
        }
    }

    private IEnumerable<ToStringExpandoObject> ReadAndDispose(TextReader reader)
    {
        using (reader)
        {
            foreach (var node in ReadNodes(reader))
            {
                yield return node;
            }
        }
    }

    private async IAsyncEnumerable<ToStringExpandoObject> ReadAndDisposeAsync(
        TextReader reader, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using (reader)
        {
            await foreach (var node in ReadNodesAsync(reader, cancellationToken))
            {
                yield return node;
            }
        }
    }

    private ToStringExpandoObject BuildRoot(IEnumerable<ToStringExpandoObject> nodes)
    {
        var root = new ToStringExpandoObject();
        root.Members.Add(Options.ListSuffix, new List<ToStringExpandoObject>(nodes));
        return root;
    }

    private static StreamReader CreateReader(Stream stream)
    {
        return new StreamReader(stream, Encoding.UTF8, true, 1024, true);
    }
}
