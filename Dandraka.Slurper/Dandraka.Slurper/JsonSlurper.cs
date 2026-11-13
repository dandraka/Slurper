using System;

namespace Dandraka.Slurper;

/// <summary>
/// Static facade kept for backwards compatibility.
/// </summary>
[Obsolete("Use JsonSlurperParser instead.")]
public static class JsonSlurper
{
    /// <summary>
    /// Specifies the suffix for properties generated 
    /// for repeated nodes, i.e. lists.
    /// Default value is "List", so for repeated nodes
    /// named "Customer", the generated property
    /// will be named "CustomerList".
    /// </summary>
    public static string ListSuffix { get; set; } = "List";

    /// <summary>
    /// Parses the given json file and returns a <c>System.Dynamic.ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="path">The full path to the json file.</param>
    /// <returns>A dynamic object generated from the json data.</returns>
    public static dynamic ParseFile(string path) => CreateParser().ParseFile(path);

    /// <summary>
    /// Parses the given json and returns a <c>System.Dynamic.ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="text">The json content.</param>
    /// <returns>A dynamic object generated from the json data.</returns>
    public static dynamic ParseText(string text) => CreateParser().ParseText(text);

    private static JsonSlurperParser CreateParser() => new JsonSlurperParser(new SlurperOptions { ListSuffix = ListSuffix });
}
