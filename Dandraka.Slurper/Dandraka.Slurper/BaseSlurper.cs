using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Dandraka.Slurper;

/// <summary>
/// Base class of the slurpers. Contains the logic that is independent of 
/// the document format: file handling, name sanitizing and the building
/// of the dynamic object tree (including lists for repeated nodes).
/// </summary>
public abstract class BaseSlurper
{
    private static readonly Regex InvalidNameChars = new Regex("[^0-9a-zA-Z]+");

    protected BaseSlurper(SlurperOptions options)
    {
        Options = options ?? new SlurperOptions();
    }

    public SlurperOptions Options { get; }

    /// <summary>
    /// Parses the given file and returns a <c>ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="path">The full path to the file.</param>
    /// <returns>A dynamic object generated from the file's data.</returns>
    public dynamic ParseFile(string path)
    {
        EnsureFileExists(path);

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ParseStream(stream);
    }

    protected static void EnsureFileExists(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"File '{path}' was not found.");
        }
    }

    /// <summary>
    /// Parses the given text and returns a <c>ToStringExpandoObject</c>.
    /// </summary>
    /// <param name="text">The document content.</param>
    /// <returns>A dynamic object generated from the document's data.</returns>
    public abstract dynamic ParseText(string text);

    /// <summary>
    /// Parses the given stream and returns a <c>ToStringExpandoObject</c>.
    /// The stream is left open.
    /// </summary>
    /// <param name="stream">A readable stream containing the document.</param>
    /// <returns>A dynamic object generated from the document's data.</returns>
    public abstract dynamic ParseStream(Stream stream);

    /// <summary>
    /// Builds the dynamic object tree of the given document.
    /// </summary>
    /// <param name="root">The root node of the document.</param>
    /// <param name="getChildren">Returns the child nodes of a node together with their (unsanitized) names.</param>
    /// <param name="getValue">Returns the text value of a node, or null if it has none.</param>
    protected ToStringExpandoObject Build<TNode>(
        TNode root,
        Func<TNode, IEnumerable<KeyValuePair<string, TNode>>> getChildren,
        Func<TNode, string> getValue)
    {
        var result = new ToStringExpandoObject();
        AddChildren(result, root, getChildren, getValue);
        return result;
    }

    private void AddChildren<TNode>(
        ToStringExpandoObject parent,
        TNode node,
        Func<TNode, IEnumerable<KeyValuePair<string, TNode>>> getChildren,
        Func<TNode, string> getValue)
    {
        foreach (var group in getChildren(node).GroupBy(c => SanitizeName(c.Key)))
        {
            var items = group.ToList();
            if (items.Count == 1)
            {
                parent.Members.Add(group.Key, BuildNode(items[0].Value, getChildren, getValue));
            }
            else
            {
                string listName = $"{group.Key}{Options.ListSuffix}";
                List<ToStringExpandoObject> newList;
                if (!parent.Members.ContainsKey(listName))
                {
                    newList = new List<ToStringExpandoObject>();
                    parent.Members.Add(listName, newList);
                }
                else
                {
                    newList = parent.Members[listName] as List<ToStringExpandoObject>;
                }
                foreach (var item in items)
                {
                    newList.Add(BuildNode(item.Value, getChildren, getValue));
                }
            }
        }
    }

    /// <summary>
    /// Builds a single node, with its value and descendants, without attaching it to a parent.
    /// </summary>
    protected ToStringExpandoObject BuildNode<TNode>(
        TNode node,
        Func<TNode, IEnumerable<KeyValuePair<string, TNode>>> getChildren,
        Func<TNode, string> getValue)
    {
        var member = new ToStringExpandoObject { Value = getValue(node) };
        AddChildren(member, node, getChildren, getValue);
        return member;
    }

    private string SanitizeName(string nodeName)
    {
        return Options.NameSanitizer != null
            ? Options.NameSanitizer(nodeName)
            : InvalidNameChars.Replace(nodeName, string.Empty);
    }
}
