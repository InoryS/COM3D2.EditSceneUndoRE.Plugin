using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace COM3D2.EditSceneUndoRE.Plugin;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class EditSceneUndoPlugin : BaseUnityPlugin
{
    public const string PluginGuid = "Github.InoryS.COM3D2.EditSceneUndoRE.Plugin";
    public const string PluginName = "COM3D2.EditSceneUndoRE.Plugin";
    public const string PluginVersion = "1.0.0";

    private static UndoSettings settings;
    private static ManualLogSource log;
    private static EditSession session;
    private Harmony harmony;
    private bool started;

    private void Awake()
    {
        settings = new UndoSettings(Config);
        log = Logger;
        harmony = Harmony.CreateAndPatchAll(typeof(EditSceneUndoPlugin), PluginGuid);
    }

    private void Start() => started = true;

    // Both games finish initializing the maid and the menu before this callback.
    [HarmonyPostfix, HarmonyPatch(typeof(SceneEdit), "OnCompleteFadeIn")]
    private static void EnterEditor(SceneEdit __instance)
    {
        if (settings == null || __instance == null || __instance.maid == null) return;
        if (session != null && session.Scene == __instance) return;

        EndSession();
        try
        {
            session = __instance.gameObject.AddComponent<EditSession>();
            session.Initialize(settings, __instance);
        }
        catch (Exception ex)
        {
            EndSession();
            log.LogError(ex);
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Maid), nameof(Maid.AllProcProp))]
    private static void PropertiesApplied(Maid __instance)
    {
        if (session != null && ReferenceEquals(session.Maid, __instance)) session.Dirty = true;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Maid), nameof(Maid.AllProcPropSeqStart))]
    private static void PropertiesQueued(Maid __instance) => PropertiesApplied(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(MaidParts), nameof(MaidParts.SetPartsColor))]
    private static void ColorChanged(MaidParts __instance)
    {
        if (session != null && ReferenceEquals(session.Maid.Parts, __instance)) session.Dirty = true;
    }

    internal static void SessionEnded(EditSession editor)
    {
        if (ReferenceEquals(session, editor)) session = null;
    }

    private static void EndSession()
    {
        if (session == null) return;
        session.enabled = false;
        Destroy(session);
        session = null;
    }

    private void OnDestroy()
    {
        // With the default BepInEx entrypoint Unity 2022 can discard its manager
        // before Start. The game will still call the patches on the editor object.
        if (!started) return;
        EndSession();
        settings = null;
        log = null;
        harmony?.UnpatchSelf();
    }
}
