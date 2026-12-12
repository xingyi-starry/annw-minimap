using System.Collections.Generic;

namespace XingyiStarry.Minimap;

internal static partial class MinimapText
{
    private static readonly Dictionary<string, (string Chinese, string English)> Catalog = new Dictionary<string, (string, string)>
    {
        ["ui_minimap"] = ("小地图", "Minimap")
    };
}
