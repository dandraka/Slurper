using System.IO;
using System.Text;
using System.Text.Json;

namespace Dandraka.Slurper;

/// <summary>
/// Implements dynamic JSON parsing, the result being a dynamic object with properties 
/// matching the json nodes. 
/// Note that if under a certain node there are multiple nodes
/// with the same name, a list property will be created. The list property's name will
/// be [common name]List, e.g. bookList.
/// </summary>
public class JsonSlurperParser : BaseSlurper
{
    public JsonSlurperParser(SlurperOptions options = null) : base(options)
    {
    }

    public override dynamic ParseText(string text)
    {
        using var jsonDoc = JsonDocument.Parse(text);
        return Build(JsonNodeAdapter.Root(jsonDoc.RootElement), JsonNodeAdapter.GetChildren, JsonNodeAdapter.GetValue);
    }

    public override dynamic ParseStream(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true);
        return ParseText(reader.ReadToEnd());
    }
}
