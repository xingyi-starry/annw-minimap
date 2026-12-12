using BepInEx;
using HarmonyLib;
using UnityEngine;
using XingyiStarry.Minimap.Ui;

namespace XingyiStarry.Minimap;

[BepInPlugin("xingyistarry.minimap", "XingyiStarry Minimap", PluginVersion)]
[BepInProcess("AnnW.exe")]
public sealed class XingyiStarryMinimapPlugin : BaseUnityPlugin
{
    public const string PluginVersion = "1.0.0";
    private Harmony? harmony;
    private SS_ANNW_Game? pendingGame;
    private MinimapPanel? panel;
    private float nextErrorLogTime;

    internal static XingyiStarryMinimapPlugin? Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        harmony = new Harmony("xingyistarry.minimap");
        harmony.PatchAll(typeof(XingyiStarryMinimapPlugin).Assembly);
        Logger.LogInfo("Minimap loaded.");
    }

    private void Update()
    {
        try
        {
            if (panel == null && pendingGame != null)
            {
                if (pendingGame.ui == null || GS_Battle.self == null || !GS_Battle.self.game_running) return;
                if (!MinimapUiKit.Ensure()) return;
                panel = MinimapPanel.Create(pendingGame.ui.transform, GS_Battle.self);
            }
            if (panel != null) panel.Tick(Time.unscaledDeltaTime);
        }
        catch (System.Exception ex)
        {
            if (Time.unscaledTime >= nextErrorLogTime)
            {
                nextErrorLogTime = Time.unscaledTime + 10f;
                Logger.LogError(ex);
            }
            ClearPanel();
        }
    }

    private void OnDestroy()
    {
        ClearPanel();
        pendingGame = null;
        harmony?.UnpatchSelf();
        if (Instance == this) Instance = null;
    }

    private void ClearPanel()
    {
        if (panel == null) return;
        panel.DisposePanel();
        panel = null;
    }

    [HarmonyPatch(typeof(SS_ANNW_Game), nameof(SS_ANNW_Game.InitRenderers))]
    private static class BattleRenderersReadyPatch
    {
        private static void Postfix(SS_ANNW_Game __instance)
        {
            if (Instance == null) return;
            Instance.ClearPanel();
            Instance.pendingGame = __instance;
        }
    }

    [HarmonyPatch(typeof(SS_ANNW_Game), nameof(SS_ANNW_Game.LeaveGame))]
    private static class BattleLeavePatch
    {
        private static void Prefix()
        {
            if (Instance == null) return;
            Instance.ClearPanel();
            Instance.pendingGame = null;
        }
    }

    [HarmonyPatch(typeof(CameraInput), "UpdateCameraEdgePan")]
    private static class EdgePanIsolationPatch
    {
        private static bool Prefix()
        {
            var current = Instance;
            if (current == null || current.panel == null || !current.panel.PointerOver) return true;
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) return true;
            return false;
        }
    }
}
