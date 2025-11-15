using HarmonyLib;
using RimWorld;
using Verse;

namespace ApocryphaLib
{
    [DefOf]
    public static class HediffDefOf_ApocryphaLib
    {
        public static HediffDef SafetyOverrides;
        static HediffDefOf_ApocryphaLib()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(HediffDefOf_ApocryphaLib));
        }
    }
    public class CompProperties_SafetyOverrideable : CompProperties
    {
        public CompProperties_SafetyOverrideable()
        {
            compClass = typeof(CompSafetyOverrideable);
        }
    }
    public class CompSafetyOverrideable : ThingComp
    {

    }
    public static class SafetyOverridesUtility
    {
        public static bool IsActive(Pawn pawn)
        {
            if (pawn == null || pawn.health == null) return false;
            return pawn.health.hediffSet.HasHediff(HediffDefOf_ApocryphaLib.SafetyOverrides);
        }
    }

    [HarmonyPatch(typeof(Verb), "get_EffectiveRange")]
    public static class Patch_Verb_get_EffectiveRange_SafetyOverrides
    {
        public static void Postfix(Verb __instance, ref float __result)
        {
            Pawn caster = __instance.CasterPawn;

            if (caster != null && SafetyOverridesUtility.IsActive(caster))
            {
                float currentRange = __result;

                if (currentRange > 19.9f)
                {
                    __result = (currentRange - 19.9f) * 0.25f + 19.9f;
                }
            }
        }
    }
}
