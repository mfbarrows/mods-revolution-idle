using System;
using System.Text;
using HarmonyLib;

namespace Codes;

/// <summary>
/// On first open of the shop code dialog, dumps every key in Const.LOCAL_PROMO_CODES
/// to the BepInEx log so you can see all client-side hardcoded promo codes.
///
/// Note: codes that require a server round-trip (CODE_WAIT path) are NOT in this
/// dictionary and will not appear here.
/// </summary>
[HarmonyPatch(typeof(DisplayShop), nameof(DisplayShop.AddCode))]
internal static class CodePatches
{
    private static bool _dumped;

    static void Prefix()
    {
        if (_dumped) return;
        _dumped = true;

        try
        {
            var dict = Const.LOCAL_PROMO_CODES;
            if (dict is null)
            {
                Plugin.Log.LogWarning("[Codes] LOCAL_PROMO_CODES is null (not yet initialised or server-side only).");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("[Codes] LOCAL_PROMO_CODES keys:");
            int count = 0;
            foreach (var kvp in dict)
            {
                sb.AppendLine($"  {kvp.Key}");
                count++;
            }

            if (count == 0)
                Plugin.Log.LogWarning("[Codes] LOCAL_PROMO_CODES is empty (may be server-side only).");
            else
                Plugin.Log.LogInfo(sb.ToString().TrimEnd());
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[Codes] Exception while dumping promo codes: {ex}");
        }
    }
}
