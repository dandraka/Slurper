using System.Collections.Generic;
using System.Text.Json;

namespace Dandraka.Slurper;

// Maps System.Text.Json elements to the node model used by BaseSlurper.
internal static class JsonNodeAdapter
{
    internal readonly struct Item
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

    public static Item Root(JsonElement element) => new Item(element, string.Empty);

    public static IEnumerable<KeyValuePair<string, Item>> GetChildren(Item node)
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

    public static string GetValue(Item node)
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
}
