using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;

namespace Dandraka.Slurper;

/// <summary>
/// Implements dynamic parsing of JSON Lines (a.k.a. NDJSON), where each line is a json document.
/// Blank lines and lines that are not valid json are skipped.
/// Each line is parsed with the same rules as <see cref="JsonSlurperParser"/>.
/// </summary>
public class JsonLinesSlurperParser : StreamingSlurper
{
    public JsonLinesSlurperParser(SlurperOptions options = null) : base(options)
    {
    }

    protected override IEnumerable<ToStringExpandoObject> ReadNodes(TextReader reader)
    {
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            if (TryParseLine(line, out var node))
            {
                yield return node;
            }
        }
    }

    protected override async IAsyncEnumerable<ToStringExpandoObject> ReadNodesAsync(
        TextReader reader, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryParseLine(line, out var node))
            {
                yield return node;
            }
        }
    }

    private bool TryParseLine(string line, out ToStringExpandoObject node)
    {
        node = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        try
        {
            using var jsonDoc = JsonDocument.Parse(line);
            node = BuildNode(JsonNodeAdapter.Root(jsonDoc.RootElement), JsonNodeAdapter.GetChildren, JsonNodeAdapter.GetValue);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
