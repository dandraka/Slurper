using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;

namespace Dandraka.Slurper;

[Obsolete("No longer used; the node's text value is returned by ToString().")]
public delegate string ToStringFunc();

/// <summary>
/// A node of a parsed document. Child nodes are available as dynamic properties, 
/// by name through the string indexer, or by position through the int indexer and enumeration.
/// </summary>
public sealed class ToStringExpandoObject : DynamicObject, IEnumerable<ToStringExpandoObject>
{
    private const NumberStyles IntStyle = NumberStyles.Integer;
    private const NumberStyles DecimalStyle = NumberStyles.Number;
    private const NumberStyles DoubleStyle = NumberStyles.Float | NumberStyles.AllowThousands;

    public IDictionary<string, object> Members { get; private set; }

    // Internal so that it doesn't hide a document node named "Value" from dynamic access.
    internal string Value { get; set; }

    public ToStringExpandoObject()
    {
        this.Members = new Dictionary<string, object>();
    }

    /// <summary>
    /// Gets a direct child by name: a node, or a list of nodes 
    /// if the name is a list name (e.g. "bookList").
    /// </summary>
    public dynamic this[string name]
    {
        get
        {
            if (this.Members.TryGetValue(name, out object member))
            {
                return member;
            }
            throw new KeyNotFoundException($"Member '{name}' was not found.");
        }
    }

    /// <summary>
    /// Gets a direct child by position. Nodes of a list are enumerated individually.
    /// </summary>
    public ToStringExpandoObject this[int index]
    {
        get
        {
            if (index >= 0)
            {
                int i = 0;
                foreach (var child in this.GetChildren())
                {
                    if (i++ == index)
                    {
                        return child;
                    }
                }
            }
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    IEnumerator<ToStringExpandoObject> IEnumerable<ToStringExpandoObject>.GetEnumerator() => this.GetChildren().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => this.GetChildren().GetEnumerator();

    private IEnumerable<ToStringExpandoObject> GetChildren()
    {
        foreach (var member in this.Members.Values)
        {
            // check for a node first, as a node is itself enumerable
            if (member is ToStringExpandoObject node)
            {
                yield return node;
            }
            else if (member is IEnumerable<ToStringExpandoObject> list)
            {
                foreach (var item in list)
                {
                    yield return item;
                }
            }
        }
    }

    public override bool TryDeleteMember(DeleteMemberBinder binder)
    {
        return this.Members.Remove(binder.Name);
    }

    public override bool TryGetMember(GetMemberBinder binder, out object result)
    {
        return this.Members.TryGetValue(binder.Name, out result);
    }

    public override bool TrySetMember(SetMemberBinder binder, object value)
    {
        this.Members[binder.Name] = value;
        return true;
    }

    public static implicit operator string(ToStringExpandoObject e) => e.ToString();

    public static implicit operator bool? (ToStringExpandoObject e)
    {
        if (bool.TryParse(e.ToString(), out bool b))
        {
            return b;
        }
        return null;
    }

    public static implicit operator int? (ToStringExpandoObject e)
    {
        if (int.TryParse(e.ToString(), IntStyle, CultureInfo.InvariantCulture, out int b))
        {
            return b;
        }
        return null;
    }

    public static implicit operator decimal? (ToStringExpandoObject e)
    {
        if (decimal.TryParse(e.ToString(), DecimalStyle, CultureInfo.InvariantCulture, out decimal b))
        {
            return b;
        }
        return null;
    }

    public static implicit operator double? (ToStringExpandoObject e)
    {
        if (double.TryParse(e.ToString(), DoubleStyle, CultureInfo.InvariantCulture, out double b))
        {
            return b;
        }
        return null;
    }

    public static implicit operator bool (ToStringExpandoObject e)
    {
        var b = (bool?)e;
        if (b.HasValue)
        {
            return b.Value;
        }
        throw new ValueConversionException(typeof(bool), e);
    }

    public static implicit operator int(ToStringExpandoObject e)
    {
        var b = (int?)e;
        if (b.HasValue)
        {
            return b.Value;
        }
        throw new ValueConversionException(typeof(int), e);
    }

    public static implicit operator decimal(ToStringExpandoObject e)
    {
        var b = (decimal?)e;
        if (b.HasValue)
        {
            return b.Value;
        }
        throw new ValueConversionException(typeof(decimal), e);
    }

    public static implicit operator double(ToStringExpandoObject e)
    {
        var b = (double?)e;
        if (b.HasValue)
        {
            return b.Value;
        }
        throw new ValueConversionException(typeof(double), e);
    }

    /// <summary>
    /// Returns the node's text value, or null if the node has none.
    /// </summary>
    public override string ToString() => this.Value;
}
