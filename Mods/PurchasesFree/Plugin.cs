using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using HarmonyLib;

namespace PurchasesFree;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null!;

    public override void Load()
    {
        Log = base.Log;
        Log.LogInfo("PurchasesFree loading...");
        new Harmony(MyPluginInfo.PLUGIN_GUID)
            .PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        Log.LogInfo("PurchasesFree loaded — all IAP purchases are now free.");
    }
}
