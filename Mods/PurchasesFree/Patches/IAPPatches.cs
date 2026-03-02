using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace PurchasesFree;

/// <summary>
/// Intercepts all IAP purchase entry points on IAPManager and directly invokes
/// RewardPurchase, bypassing both Unity IAP and the Steam storefront entirely.
///
/// Unity IAP path:  Buy*() ──► BuyProductID ──► Store ──► ProcessPurchase ──► OnProductPurchaseSucceed ──► RewardPurchase
/// Steam path:      InitPurchase ──► Steam txn ──► OnPurchaseFinished ──► RewardPurchase
///
/// We cut both chains at the earliest public entry point and call RewardPurchase directly.
/// </summary>
[HarmonyPatch]
internal static class IAPPatches
{
    // RewardPurchase(string id, int quantity, bool isRestore) is protected —
    // resolved once at startup with a hard fail if the name changes.
    private static readonly MethodInfo RewardPurchaseMethod =
        AccessTools.Method(typeof(IAPManager), "RewardPurchase")
        ?? throw new InvalidOperationException(
            "[PurchasesFree] Could not find IAPManager.RewardPurchase. Has the game updated?");

    // curItemId tracks an in-progress Steam order — private native field, may not
    // be promoted into the IL2CPP interop wrapper. Optional: warn if absent.
    private static readonly FieldInfo? CurItemIdField =
        FindFieldOptional(typeof(IAPManager), "curItemId");

    // OnPurchaseFinished is a private Steam callback — optional for the same reason.
    private static readonly MethodInfo? OnPurchaseFinishedMethod =
        FindMethodOptional(typeof(IAPManager), "OnPurchaseFinished");

    // Steam item ID → Unity product ID string
    private static readonly Dictionary<int, string> SteamToProductId = new()
    {
        { IAPManager.STEAM_REMOVE_ADS,       IAPManager.REMOVE_ADS       },
        { IAPManager.STEAM_SOULS_PACK_1,     IAPManager.SOULS_PACK_1     },
        { IAPManager.STEAM_SOULS_PACK_2,     IAPManager.SOULS_PACK_2     },
        { IAPManager.STEAM_SOULS_PACK_3,     IAPManager.SOULS_PACK_3     },
        { IAPManager.STEAM_SOULS_PACK_4,     IAPManager.SOULS_PACK_4     },
        { IAPManager.STEAM_SOULS_PACK_5,     IAPManager.SOULS_PACK_5     },
        { IAPManager.STEAM_START_PACK_1,     IAPManager.START_PACK_1     },
        { IAPManager.STEAM_INFINITY_PACK_1,  IAPManager.INFINITY_PACK_1  },
        { IAPManager.STEAM_ETERNITY_PACK_1,  IAPManager.ETERNITY_PACK_1  },
        { IAPManager.STEAM_ASTROLOGY_PACK_1, IAPManager.ASTROLOGY_PACK_1 },
        { IAPManager.STEAM_MINERALS_PACK_1,  IAPManager.MINERALS_PACK_1  },
    };

    private static FieldInfo? FindFieldOptional(Type type, string name)
    {
        var f = AccessTools.Field(type, name);
        if (f is null)
            Plugin.Log.LogWarning($"[PurchasesFree] Optional field '{name}' not found in {type.Name} — related feature disabled.");
        return f;
    }

    private static MethodInfo? FindMethodOptional(Type type, string name)
    {
        var m = AccessTools.Method(type, name);
        if (m is null)
            Plugin.Log.LogWarning($"[PurchasesFree] Optional method '{name}' not found in {type.Name} — related patch skipped.");
        return m;
    }

    private static void Reward(IAPManager instance, string productId, int quantity = 1)
    {
        Plugin.Log.LogInfo($"[PurchasesFree] Granting {productId} x{quantity} for free.");
        RewardPurchaseMethod.Invoke(instance, new object[] { productId, quantity, false });
    }

    // =========================================================================
    // Unity IAP path — each Buy* method maps to a known product ID constant.
    // All are public instance methods → nameof() gives compile-time safety.
    // =========================================================================

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyRemoveAds))]
    [HarmonyPrefix]
    static bool BuyRemoveAds(IAPManager __instance)
    {
        Reward(__instance, IAPManager.REMOVE_ADS);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuySoulPack1))]
    [HarmonyPrefix]
    static bool BuySoulPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.SOULS_PACK_1);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuySoulPack2))]
    [HarmonyPrefix]
    static bool BuySoulPack2(IAPManager __instance)
    {
        Reward(__instance, IAPManager.SOULS_PACK_2);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuySoulPack3))]
    [HarmonyPrefix]
    static bool BuySoulPack3(IAPManager __instance)
    {
        Reward(__instance, IAPManager.SOULS_PACK_3);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuySoulPack4))]
    [HarmonyPrefix]
    static bool BuySoulPack4(IAPManager __instance)
    {
        Reward(__instance, IAPManager.SOULS_PACK_4);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuySoulPack5))]
    [HarmonyPrefix]
    static bool BuySoulPack5(IAPManager __instance)
    {
        Reward(__instance, IAPManager.SOULS_PACK_5);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyStartPack1))]
    [HarmonyPrefix]
    static bool BuyStartPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.START_PACK_1);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyInfinityPack1))]
    [HarmonyPrefix]
    static bool BuyInfinityPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.INFINITY_PACK_1);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyEternityPack1))]
    [HarmonyPrefix]
    static bool BuyEternityPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.ETERNITY_PACK_1);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyAstrologyPack1))]
    [HarmonyPrefix]
    static bool BuyAstrologyPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.ASTROLOGY_PACK_1);
        return false;
    }

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.BuyMineralsPack1))]
    [HarmonyPrefix]
    static bool BuyMineralsPack1(IAPManager __instance)
    {
        Reward(__instance, IAPManager.MINERALS_PACK_1);
        return false;
    }

    // =========================================================================
    // Steam path — InitPurchase(int itemid, string description) maps item ID
    // to product string and rewards immediately without a network round-trip.
    // =========================================================================

    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.InitPurchase))]
    [HarmonyPrefix]
    static bool InitPurchase(IAPManager __instance, int itemid)
    {
        if (SteamToProductId.TryGetValue(itemid, out var productId))
            Reward(__instance, productId);
        else
            Plugin.Log.LogWarning($"[PurchasesFree] Unknown Steam item ID {itemid} — no reward granted.");

        // Clear the in-progress order tracker so subsequent purchases aren't blocked.
        CurItemIdField?.SetValue(__instance, 0);
        return false;
    }

    // FinalizePurchase confirms a Steam transaction with a real order ID.
    // Since we never started a real transaction, swallow this call.
    [HarmonyPatch(typeof(IAPManager), nameof(IAPManager.FinalizePurchase))]
    [HarmonyPrefix]
    static bool FinalizePurchase() => false;

    // OnPurchaseFinished(AppId, ulong, bool) is the Steam callback that would
    // normally be triggered when the transaction completes. Since we intercepted
    // InitPurchase before a real transaction started, Steam may still fire this
    // with success=false. No-op it to prevent spurious failure popups or cooldowns.
    [HarmonyPatch]
    internal static class OnPurchaseFinished_Patch
    {
        static MethodBase? TargetMethod() => OnPurchaseFinishedMethod;
        static bool Prefix() => false;
    }

    // BuySubscription is declared on BundleIAP<T> with RVA: -1 on IAPManager,
    // meaning the IL2CPP interop may not expose it under typeof(IAPManager).
    // We return null on failure so Harmony skips the patch without killing PatchAll.
    [HarmonyPatch]
    internal static class BuySubscription_Patch
    {
        static MethodBase? TargetMethod()
        {
            var m = AccessTools.Method(typeof(IAPManager), "BuySubscription");
            if (m is null)
                Plugin.Log.LogWarning("[PurchasesFree] BuySubscription not found in interop — patch skipped.");
            return m;
        }

        static bool Prefix(string newProductID)
        {
            Plugin.Log.LogWarning($"[PurchasesFree] BuySubscription({newProductID}) intercepted — not yet rewarded (no subscription product IDs defined).");
            return false;
        }
    }
}
