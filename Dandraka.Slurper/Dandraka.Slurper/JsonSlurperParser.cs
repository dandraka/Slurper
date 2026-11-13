using System.Collections.Generic;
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
        return Build(new Item(jsonDoc.RootElement, string.Empty), GetChildren, GetValue);
    }

    public override dynamic ParseStream(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true);
        return ParseText(reader.ReadToEnd());
    }

    private static IEnumerable<KeyValuePair<string, Item>> GetChildren(Item node)
    {
        switch (node.Element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in node.Element.EnumerateObject())
                {
                    yield return new KeyValuePair<string, Item>(property.Name, new Item(property.Value, property.Name));
                }
                break;
            case JsonValueKind.Array:
                // array items are named after the property holding the array
                foreach (var element in node.Element.EnumerateArray())
                {
                    yield return new KeyValuePair<string, Item>(node.ArrayItemName, new Item(element, string.Empty));
                }
                break;
        }
    }

    private static string GetValue(Item node)
    {
        switch (node.Element.ValueKind)
        {
            case JsonValueKind.String:
                return node.Element.GetString();
            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
                // ToStringExpandoObject takes care about conversion
                return node.Element.GetRawText();
            default:
                return null;
        }
    }

    private readonly struct Item
    {
        public Item(JsonElement element, string arrayItemName)
        {
            Element = element;
            ArrayItemName = arrayItemName;
        }

        public JsonElement Element { get; }

        // Empty for the root and for array items, which are nameless.
        public string ArrayItemName { get; }
    }
}
