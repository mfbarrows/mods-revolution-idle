using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using HarmonyLib;

namespace AntiCheatDisable;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null!;
    private Harmony _harmony = null!;

    public override void Load()
    {
        Log = base.Log;
        Log.LogInfo("AntiCheatDisable loading...");

        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        // PatchAll on the assembly picks up all [HarmonyPatch] classes,
        // including nested patch classes inside DetectorPatches.
        _harmony.PatchAll(System.Reflection.Assembly.GetExecutingAssembly());

        Log.LogInfo("AntiCheatDisable loaded — all anti-cheat systems neutralised.");
    }
}
