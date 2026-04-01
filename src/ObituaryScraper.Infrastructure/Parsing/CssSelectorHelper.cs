using System.Text.RegularExpressions;

namespace ObituaryScraper.Infrastructure.Parsing;

/// <summary>
/// Converts a subset of CSS selectors to XPath expressions compatible with HtmlAgilityPack.
/// Supports: element, .class, #id, element.class, element#id, ancestor descendant, and combinations.
/// </summary>
public static class CssSelectorHelper
{
    /// <summary>
    /// Converts a CSS selector string to an XPath expression.
    /// </summary>
    public static string ToXPath(string cssSelector)
    {
        // Split on whitespace to handle descendant combinator
        var parts = cssSelector.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var xpathParts = new List<string>();

        foreach (var part in parts)
        {
            xpathParts.Add(ConvertSingleSelector(part));
        }

        // Join with descendant axis (.//...)
        if (xpathParts.Count == 1)
            return ".//" + xpathParts[0];

        // Build nested descendant path
        var result = ".//" + xpathParts[0];
        for (int i = 1; i < xpathParts.Count; i++)
        {
            result += "//" + xpathParts[i];
        }
        return result;
    }

    private static string ConvertSingleSelector(string selector)
    {
        // Handle id selector: #id or element#id
        var idMatch = Regex.Match(selector, @"^([a-zA-Z][\w-]*)?(#[\w-]+)(.*)$");
        if (idMatch.Success)
        {
            var element = string.IsNullOrEmpty(idMatch.Groups[1].Value) ? "*" : idMatch.Groups[1].Value;
            var id = idMatch.Groups[2].Value.TrimStart('#');
            var rest = idMatch.Groups[3].Value;
            var classConditions = ParseClassConditions(rest);
            return $"{element}[@id='{id}'{classConditions}]";
        }

        // Handle class selector(s): element.class1.class2 or .class1.class2
        if (selector.Contains('.'))
        {
            var dotIndex = selector.IndexOf('.');
            var element = dotIndex == 0 ? "*" : selector.Substring(0, dotIndex);
            var classesStr = selector.Substring(dotIndex);
            var classConditions = ParseClassConditions(classesStr);
            return $"{element}[{classConditions.TrimStart(' ').TrimStart('a').TrimStart('n').TrimStart('d').TrimStart(' ')}]";
        }

        // Plain element
        return selector == "*" ? "*" : selector;
    }

    private static string ParseClassConditions(string classesStr)
    {
        if (string.IsNullOrEmpty(classesStr))
            return string.Empty;

        var classes = classesStr.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var conditions = classes.Select(c => $"contains(concat(' ', normalize-space(@class), ' '), ' {c} ')");
        return " and " + string.Join(" and ", conditions);
    }

    /// <summary>
    /// Converts a simple CSS selector to XPath for use within a context node (relative).
    /// </summary>
    public static string ToRelativeXPath(string cssSelector)
    {
        return ToXPath(cssSelector);
    }
}
