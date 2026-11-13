using System;

namespace Dandraka.Slurper;

/// <summary>
/// Static facade kept for backwards compatibility.
/// </summary>
[Obsolete("Use XmlSlurperParser instead.")]
public static class XmlSlurper
{
    /// <summary>
    /// Specifies the suffix for properties generated 
    /// for repeated xml nodes, i.e. lists.
    /// Default value is "List", so for repeated nodes
    /// named "Customer", the generated property
    /// will be named "CustomerList".
    /// </summary>
    public static string ListSuffix { get; set; } = "List";

    /// <summary>
    /// Parses the given xml file and returns a <c>System.Dynamic.ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="path">The full path to the xml file.</param>
    /// <returns>A dynamic object generated from the xml data.</returns>
    public static dynamic ParseFile(string path) => CreateParser().ParseFile(path);

    /// <summary>
    /// Parses the given xml and returns a <c>System.Dynamic.ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="text">The xml content.</param>
    /// <returns>A dynamic object generated from the xml data.</returns>
    public static dynamic ParseText(string text) => CreateParser().ParseText(text);

    private static XmlSlurperParser CreateParser() => new XmlSlurperParser(new XmlSlurperOptions { ListSuffix = ListSuffix });
}
