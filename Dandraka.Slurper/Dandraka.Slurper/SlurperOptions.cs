using System;
using System.Xml;

namespace Dandraka.Slurper;

/// <summary>
/// Options shared by all slurper implementations.
/// </summary>
public class SlurperOptions
{
    /// <summary>
    /// Specifies the suffix for properties generated 
    /// for repeated nodes, i.e. lists.
    /// Default value is "List", so for repeated nodes
    /// named "Customer", the generated property
    /// will be named "CustomerList".
    /// </summary>
    public string ListSuffix { get; set; } = "List";

    /// <summary>
    /// Converts a node name to a property name. 
    /// When null, all characters other than letters and digits are removed.
    /// </summary>
    public Func<string, string> NameSanitizer { get; set; }
}

/// <summary>
/// Options for <see cref="XmlSlurperParser"/>.
/// </summary>
public class XmlSlurperOptions : SlurperOptions
{
    /// <summary>
    /// Specifies how DTDs are handled. 
    /// Default is <c>Ignore</c>: a DOCTYPE is accepted but never processed or resolved.
    /// External entities are never resolved.
    /// </summary>
    public DtdProcessing DtdProcessing { get; set; } = DtdProcessing.Ignore;
}
