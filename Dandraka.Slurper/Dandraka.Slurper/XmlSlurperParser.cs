using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;

namespace Dandraka.Slurper;

/// <summary>
/// Implements dynamic XML parsing, the result being a dynamic object with properties 
/// matching the xml nodes. 
/// Note that if under a certain node there are multiple nodes
/// with the same name, a list property will be created. The list property's name will
/// be [common name]List, e.g. bookList.
/// </summary>
public class XmlSlurperParser : BaseSlurper
{
    private readonly XmlSlurperOptions xmlOptions;

    public XmlSlurperParser(XmlSlurperOptions options = null) : base(options ?? new XmlSlurperOptions())
    {
        xmlOptions = (XmlSlurperOptions)Options;
    }

    public override dynamic ParseText(string text)
    {
        using var textReader = new StringReader(text);
        return Parse(textReader, null);
    }

    public override dynamic ParseStream(Stream stream)
    {
        return Parse(null, stream);
    }

    private dynamic Parse(TextReader textReader, Stream stream)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = xmlOptions.DtdProcessing,
            XmlResolver = null
        };

        using var reader = textReader != null
            ? XmlReader.Create(textReader, settings)
            : XmlReader.Create(stream, settings);

        var xmlDoc = new XmlDocument();
        xmlDoc.Load(reader);

        return Build<XmlNode>(xmlDoc.DocumentElement, GetChildren, GetValue);
    }

    private static IEnumerable<KeyValuePair<string, XmlNode>> GetChildren(XmlNode node)
    {
        // comments, text and cdata nodes are not children, 
        // text and cdata are directly added as value
        foreach (var child in node.ChildNodes.OfType<XmlElement>())
        {
            yield return new KeyValuePair<string, XmlNode>(child.LocalName, child);
        }

        if (node.Attributes != null)
        {
            foreach (var attribute in node.Attributes.OfType<XmlAttribute>())
            {
                yield return new KeyValuePair<string, XmlNode>(attribute.LocalName, attribute);
            }
        }
    }

    private static string GetValue(XmlNode node)
    {
        if (node is XmlAttribute attribute)
        {
            return attribute.Value;
        }

        return node.ChildNodes.OfType<XmlNode>().FirstOrDefault(
            c => c.NodeType == XmlNodeType.Text || c.NodeType == XmlNodeType.CDATA)?.Value;
    }
}
