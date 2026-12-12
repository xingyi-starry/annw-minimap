using HarmonyLib;
using TMPro;
using UnityEngine;

namespace XingyiStarry.Minimap.Ui;

internal sealed class MinimapLocalizedText : MonoBehaviour
{
    private TMP_Text? label;
    private string source = "";

    internal static void Set(TMP_Text target, string value)
    {
        var binding = target.GetComponent<MinimapLocalizedText>() ?? target.gameObject.AddComponent<MinimapLocalizedText>();
        binding.label = target;
        binding.source = value;
        binding.enabled = true;
        binding.Render();
    }

    private void OnEnable() { MinimapText.LanguageChanged += Render; Render(); }
    private void OnDisable() => MinimapText.LanguageChanged -= Render;

    private void Render()
    {
        if (label != null) label.text = MinimapText.Render(source);
    }
}

[HarmonyPatch(typeof(LAN), "Init")]
internal static class MinimapLanguageInitPatch
{
    private static void Postfix(LAN __instance) => MinimapText.SetLanguage(__instance.cur_language == LocalizedLanguage.zh_CN);
}

[HarmonyPatch(typeof(LAN), nameof(LAN.ChangeLanguage))]
internal static class MinimapLanguageChangePatch
{
    private static void Postfix(LAN __instance) => MinimapText.SetLanguage(__instance.cur_language == LocalizedLanguage.zh_CN);
}
