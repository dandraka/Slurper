using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Dandraka.Slurper;

/// <summary>
/// Implements dynamic parsing of delimited text (CSV, TSV, etc.), the result being a dynamic object 
/// with a list property (see <see cref="StreamingSlurper"/>) holding one node per row. 
/// Each row has one property per column, named after the header; values are text and 
/// convert to numbers and booleans like in all other slurpers.
/// <para>
/// Fields follow RFC 4180 quoting: they may be enclosed in double quotes, which allows delimiters 
/// and line breaks inside the value, and a double quote is written as two. Line breaks inside quoted fields
/// are returned as \n. Empty lines are skipped. A row with fewer fields than the header 
/// has only the properties it has values for; fields beyond the header get a generated name.
/// </para>
/// </summary>
public class CsvSlurperParser : StreamingSlurper
{
    /// <param name="delimiter">The field delimiter, e.g. '\t' for TSV. Default is comma.</param>
    /// <param name="hasHeader">
    /// Whether the first row contains the column names. Default is true. 
    /// Header names are trimmed; blank ones are replaced by a generated name.
    /// </param>
    /// <param name="fieldNamePrefix">
    /// The prefix of generated column names, which are the prefix followed by the 
    /// 1-based column number (Field1, Field2 etc.). Used if there is no header or the header is incomplete.
    /// </param>
    /// <param name="options">Options shared with all slurpers, like the list suffix.</param>
    public CsvSlurperParser(char delimiter = ',', bool hasHeader = true, string fieldNamePrefix = "Field", SlurperOptions options = null) 
        : base(options)
    {
        if (delimiter == '"' || delimiter == '\r' || delimiter == '\n')
        {
            throw new ArgumentException("The delimiter cannot be a double quote or a line break.", nameof(delimiter));
        }

        Delimiter = delimiter;
        HasHeader = hasHeader;
        FieldNamePrefix = fieldNamePrefix ?? throw new ArgumentNullException(nameof(fieldNamePrefix));
    }

    public char Delimiter { get; }

    public bool HasHeader { get; }

    public string FieldNamePrefix { get; }

    protected override IEnumerable<ToStringExpandoObject> ReadNodes(TextReader reader)
    {
        var builder = new CsvRecordBuilder(Delimiter);
        string[] names = null;

        string line;
        while ((line = reader.ReadLine()) != null)
        {
            if (line.Length == 0 && !builder.IsPending)
            {
                continue;
            }
            var record = builder.AddLine(line);
            if (record != null && TryCreateRow(record, ref names, out var node))
            {
                yield return node;
            }
        }

        var last = builder.Flush();
        if (last != null && TryCreateRow(last, ref names, out var lastNode))
        {
            yield return lastNode;
        }
    }

    protected override async IAsyncEnumerable<ToStringExpandoObject> ReadNodesAsync(
        TextReader reader, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var builder = new CsvRecordBuilder(Delimiter);
        string[] names = null;

        string line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (line.Length == 0 && !builder.IsPending)
            {
                continue;
            }
            var record = builder.AddLine(line);
            if (record != null && TryCreateRow(record, ref names, out var node))
            {
                yield return node;
            }
        }

        var last = builder.Flush();
        if (last != null && TryCreateRow(last, ref names, out var lastNode))
        {
            yield return lastNode;
        }
    }

    // Consumes the header record (returns false) or turns a data record into a row node.
    private bool TryCreateRow(string[] record, ref string[] names, out ToStringExpandoObject node)
    {
        node = null;
        if (names == null)
        {
            if (HasHeader)
            {
                names = GetHeaderNames(record);
                return false;
            }
            names = Array.Empty<string>();
        }

        node = BuildNode(new Cell(null, names, record), GetChildren, GetValue);
        return true;
    }

    private string[] GetHeaderNames(string[] record)
    {
        var names = new string[record.Length];
        for (int i = 0; i < record.Length; i++)
        {
            names[i] = string.IsNullOrWhiteSpace(record[i]) ? GeneratedName(i) : record[i].Trim();
        }
        return names;
    }

    private string GeneratedName(int index) => $"{FieldNamePrefix}{index + 1}";

    private IEnumerable<KeyValuePair<string, Cell>> GetChildren(Cell node)
    {
        if (node.Row == null)
        {
            yield break;
        }

        for (int i = 0; i < node.Row.Length; i++)
        {
            string name = i < node.Names.Length ? node.Names[i] : GeneratedName(i);
            yield return new KeyValuePair<string, Cell>(name, new Cell(node.Row[i], null, null));
        }
    }

    private static string GetValue(Cell node) => node.Value;

    // A row (Row set, no value) or a single field of a row (value only).
    private readonly struct Cell
    {
        public Cell(string value, string[] names, string[] row)
        {
            Value = value;
            Names = names;
            Row = row;
        }

        public string Value { get; }

        public string[] Names { get; }

        public string[] Row { get; }
    }
}
