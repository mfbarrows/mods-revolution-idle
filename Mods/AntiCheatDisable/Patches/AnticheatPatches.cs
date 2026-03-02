using HarmonyLib;
using BepInEx.Logging;

namespace AntiCheatDisable;

/// <summary>
/// Patches the game's own Anticheat MonoBehaviour (global namespace, TypeDefIndex 2883).
/// RVAs from Il2CppDumper dump.cs:
///   BanPlayer                    0x32ABF0
///   ObscuredCheatingDetected     0x32AD10
///   PreventDebuggerAttachment    0x32AD50
///   PreventSpeedHack             0x32ADD0
/// </summary>
[HarmonyPatch]
internal static class AnticheatPatches
{
    private static ManualLogSource Log => Plugin.Log;

    // ---------------------------------------------------------------------------
    // BanPlayer — terminal endpoint for ALL detectors. No-op'ing this is the
    // single safest catch-all regardless of which detection path fires.
    // ---------------------------------------------------------------------------
    [HarmonyPatch(typeof(Anticheat), nameof(Anticheat.BanPlayer))]
    [HarmonyPrefix]
    private static bool BanPlayer_Prefix(string reason)
    {
        Log.LogWarning($"[AntiCheatDisable] BanPlayer suppressed. Reason: {reason}");
        return false; // skip original
    }

    // ---------------------------------------------------------------------------
    // ObscuredCheatingDetected — callback invoked when a memory-edited Obscured
    // variable is detected. Suppress before it reaches BanPlayer.
    // ---------------------------------------------------------------------------
    [HarmonyPatch(typeof(Anticheat), "ObscuredCheatingDetected")]
    [HarmonyPrefix]
    private static bool ObscuredCheatingDetected_Prefix()
    {
        Log.LogWarning("[AntiCheatDisable] ObscuredCheatingDetected suppressed.");
        return false;
    }

    // ---------------------------------------------------------------------------
    // PreventDebuggerAttachment — blocks debugger. Suppress so debugging works.
    // ---------------------------------------------------------------------------
    [HarmonyPatch(typeof(Anticheat), "PreventDebuggerAttachment")]
    [HarmonyPrefix]
    private static bool PreventDebuggerAttachment_Prefix()
    {
        return false;
    }

    // ---------------------------------------------------------------------------
    // PreventSpeedHack — game's own speed-hack check (separate from ACTk).
    // ---------------------------------------------------------------------------
    [HarmonyPatch(typeof(Anticheat), "PreventSpeedHack")]
    [HarmonyPrefix]
    private static bool PreventSpeedHack_Prefix()
    {
        return false;
    }
}
