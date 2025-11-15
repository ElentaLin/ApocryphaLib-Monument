using HarmonyLib;
using Verse;

namespace ApocryphaLib 
{

    [HarmonyPatch(typeof(HediffComp_Invisibility), "ForcedVisible", MethodType.Getter)]
    public static class Patch_HediffComp_Invisibility_ForcedVisible
    {
        [HarmonyPrepare]
        public static bool Prepare()
        {
            bool royaltyActive = ModsConfig.RoyaltyActive;
            if (!royaltyActive)
            {
                Log.Warning("[ApocryphaLib] Royalty DLC not active. Skipping Invisibility patch.");
            }
            return royaltyActive;
        }

        [HarmonyPostfix]
        public static void ForcedVisiblePostfix(ref bool __result, HediffComp_Invisibility __instance)
        {
            if (__result)
            {
                return;
            }

            Pawn pawn = __instance.Pawn;
            if (pawn != null && pawn.health != null)
            {
                if (pawn.health.hediffSet.HasHediff(HediffDef.Named("Detected")))
                {
                    __result = true;
                }
            }
        }
    }
}
