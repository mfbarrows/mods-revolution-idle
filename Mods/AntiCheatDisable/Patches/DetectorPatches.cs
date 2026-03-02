using System;
using System.Reflection;
using HarmonyLib;
using BepInEx.Logging;
using CodeStage.AntiCheat.Detectors;
using CodeStage.AntiCheat.ObscuredTypes;

namespace AntiCheatDisable;

/// <summary>
/// Patches the four ACTk detectors (CodeStage.AntiCheat.Detectors namespace).
///
/// Rules:
///   - Public methods: [HarmonyPatch(typeof(T), nameof(T.Method))] — compile-time safe.
///   - Private/protected methods: TargetMethod() with Require() — throws immediately on name mismatch.
///   - Optional types (WallHackDetector): TargetMethod() returns null only when the type itself
///     is absent from the interop layer; logs a warning so it's visible.
/// </summary>
[HarmonyPatch]
internal static class DetectorPatches
{
    private static ManualLogSource Log => Plugin.Log;

    // Throws immediately if the method is not found, rather than letting Harmony
    // produce a cryptic null-method exception later.
    private static MethodBase Require(MethodBase? m, string description)
        => m ?? throw new InvalidOperationException(
               $"[AntiCheatDisable] Required method not found: {description}. " +
               "The game may have updated — review DetectorPatches.");

    // =========================================================================
    // InjectionDetector
    // =========================================================================

    // Private override — looked up by name, throws if absent.
    [HarmonyPatch]
    internal static class InjectionDetector_StartDetectionAutomatically_Patch
    {
        static MethodBase TargetMethod() => Require(
            AccessTools.Method(typeof(InjectionDetector), "StartDetectionAutomatically"),
            "InjectionDetector.StartDetectionAutomatically");

        static bool Prefix()
        {
            Log.LogInfo("[AntiCheatDisable] InjectionDetector.StartDetectionAutomatically suppressed.");
            return false;
        }
    }

    // Public static — compile-time safe via nameof.
    [HarmonyPatch(typeof(InjectionDetector), nameof(InjectionDetector.StartDetection),
        new System.Type[] { })]
    [HarmonyPrefix]
    private static bool InjectionDetector_StartDetection_Prefix()
    {
        Log.LogInfo("[AntiCheatDisable] InjectionDetector.StartDetection() suppressed.");
        return false;
    }

    // =========================================================================
    // ObscuredCheatingDetector
    // =========================================================================

    // Protected override — looked up by name, throws if absent.
    [HarmonyPatch]
    internal static class ObscuredCheatingDetector_StartDetectionAutomatically_Patch
    {
        static MethodBase TargetMethod() => Require(
            AccessTools.Method(typeof(ObscuredCheatingDetector), "StartDetectionAutomatically"),
            "ObscuredCheatingDetector.StartDetectionAutomatically");

        static bool Prefix()
        {
            Log.LogInfo("[AntiCheatDisable] ObscuredCheatingDetector.StartDetectionAutomatically suppressed.");
            return false;
        }
    }

    // internal void OnCheatingDetected(IObscuredType, bool, object, object) — 4-arg current overload.
    // Looked up by name+arity via GetDeclaredMethods to avoid IL2CPP object type mismatches.
    [HarmonyPatch]
    internal static class ObscuredCheatingDetector_OnCheatingDetected4_Patch
    {
        static MethodBase TargetMethod()
        {
            var candidates = AccessTools.GetDeclaredMethods(typeof(ObscuredCheatingDetector))
                .FindAll(m => m.Name == "OnCheatingDetected" && m.GetParameters().Length == 4);
            if (candidates.Count == 0)
                throw new InvalidOperationException(
                    "[AntiCheatDisable] Required method not found: ObscuredCheatingDetector.OnCheatingDetected(4-arg).");
            return candidates[0];
        }

        static bool Prefix()
        {
            Log.LogWarning("[AntiCheatDisable] ObscuredCheatingDetector.OnCheatingDetected (4-arg) suppressed.");
            return false;
        }
    }

    // internal void OnCheatingDetected(IObscuredType, object, object) — 3-arg obsolete overload.
    [HarmonyPatch]
    internal static class ObscuredCheatingDetector_OnCheatingDetected3_Patch
    {
        static MethodBase TargetMethod()
        {
            var candidates = AccessTools.GetDeclaredMethods(typeof(ObscuredCheatingDetector))
                .FindAll(m => m.Name == "OnCheatingDetected" && m.GetParameters().Length == 3);
            if (candidates.Count == 0)
                throw new InvalidOperationException(
                    "[AntiCheatDisable] Required method not found: ObscuredCheatingDetector.OnCheatingDetected(3-arg).");
            return candidates[0];
        }

        static bool Prefix()
        {
            Log.LogWarning("[AntiCheatDisable] ObscuredCheatingDetector.OnCheatingDetected (3-arg) suppressed.");
            return false;
        }
    }

    // Public — compile-time safe via nameof.
    [HarmonyPatch(typeof(ObscuredCheatingDetector), nameof(ObscuredCheatingDetector.TriggerDetection))]
    [HarmonyPrefix]
    private static bool ObscuredCheatingDetector_TriggerDetection_Prefix() => false;

    // =========================================================================
    // SpeedHackDetector
    // =========================================================================

    // Protected override — looked up by name, throws if absent.
    [HarmonyPatch]
    internal static class SpeedHackDetector_StartDetectionAutomatically_Patch
    {
        static MethodBase TargetMethod() => Require(
            AccessTools.Method(typeof(SpeedHackDetector), "StartDetectionAutomatically"),
            "SpeedHackDetector.StartDetectionAutomatically");

        static bool Prefix()
        {
            Log.LogInfo("[AntiCheatDisable] SpeedHackDetector.StartDetectionAutomatically suppressed.");
            return false;
        }
    }

    // Private — looked up by name, throws if absent.
    [HarmonyPatch]
    internal static class SpeedHackDetector_IsTicksCheated_Patch
    {
        static MethodBase TargetMethod() => Require(
            AccessTools.Method(typeof(SpeedHackDetector), "IsTicksCheated"),
            "SpeedHackDetector.IsTicksCheated");

        static bool Prefix(ref bool __result)
        {
            __result = false;
            return false;
        }
    }

    // Public — compile-time safe via nameof.
    [HarmonyPatch(typeof(SpeedHackDetector), nameof(SpeedHackDetector.TriggerDetection))]
    [HarmonyPrefix]
    private static bool SpeedHackDetector_TriggerDetection_Prefix() => false;

    // =========================================================================
    // TimeCheatingDetector
    // =========================================================================

    // Protected override — looked up by name, throws if absent.
    [HarmonyPatch]
    internal static class TimeCheatingDetector_StartDetectionAutomatically_Patch
    {
        static MethodBase TargetMethod() => Require(
            AccessTools.Method(typeof(TimeCheatingDetector), "StartDetectionAutomatically"),
            "TimeCheatingDetector.StartDetectionAutomatically");

        static bool Prefix()
        {
            Log.LogInfo("[AntiCheatDisable] TimeCheatingDetector.StartDetectionAutomatically suppressed.");
            return false;
        }
    }

    // Public methods — compile-time safe via nameof.
    [HarmonyPatch(typeof(TimeCheatingDetector), nameof(TimeCheatingDetector.ForceCheck))]
    [HarmonyPrefix]
    private static bool TimeCheatingDetector_ForceCheck_Prefix(ref bool __result)
    {
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(TimeCheatingDetector), nameof(TimeCheatingDetector.ForceCheckEnumerator))]
    [HarmonyPrefix]
    private static bool TimeCheatingDetector_ForceCheckEnumerator_Prefix() => false;

    [HarmonyPatch(typeof(TimeCheatingDetector), nameof(TimeCheatingDetector.ForceCheckTask))]
    [HarmonyPrefix]
    private static bool TimeCheatingDetector_ForceCheckTask_Prefix() => false;

    // =========================================================================
    // WallHackDetector — type may be absent from the interop layer entirely.
    // Null TargetMethod is intentional here; log so it's visible.
    // =========================================================================

    [HarmonyPatch]
    internal static class WallHackDetector_StartDetectionAutomatically_Patch
    {
        static MethodBase? TargetMethod()
        {
            var t = AccessTools.TypeByName("CodeStage.AntiCheat.Detectors.WallHackDetector");
            if (t is null)
            {
                Plugin.Log.LogWarning("[AntiCheatDisable] WallHackDetector type not found in interop — skipping patch.");
                return null;
            }
            return Require(
                AccessTools.Method(t, "StartDetectionAutomatically"),
                "WallHackDetector.StartDetectionAutomatically");
        }

        static bool Prefix() => false;
    }
}
