using System;
using System.Text.RegularExpressions;

namespace XingyiStarry.Minimap;

internal static partial class MinimapText
{
    private static readonly Regex Placeholder = new Regex(@"\$\{([a-z0-9_]+)\}", RegexOptions.CultureInvariant);
    internal static bool IsChinese { get; private set; }
    internal static event Action? LanguageChanged;

    internal static void SetLanguage(bool chinese)
    {
        if (IsChinese == chinese) return;
        IsChinese = chinese;
        LanguageChanged?.Invoke();
    }

    internal static string Render(string template)
    {
        if (string.IsNullOrEmpty(template) || template.IndexOf("${", StringComparison.Ordinal) < 0) return template;
        return Placeholder.Replace(template, match => Catalog.TryGetValue(match.Groups[1].Value, out var text)
            ? IsChinese ? text.Chinese : text.English
            : match.Value);
    }
}
