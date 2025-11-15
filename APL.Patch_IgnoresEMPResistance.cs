using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ApocryphaLib 
{
    public class CompProperties_IgnoresEMPResistance : CompProperties
    {
        public CompProperties_IgnoresEMPResistance()
        {
            compClass = typeof(CompIgnoresEMPResistance);
        }
    }
    public class CompIgnoresEMPResistance : ThingComp
    {

    }
    public static class EMPResistPenetrationContext
    {
        public static Pawn currentPawn; 
        public static StatDef targetStat; 
        public static float? overriddenValue; 
        public static void Set(Pawn victim, float value, StatDef stat)
        {
            currentPawn = victim;
            overriddenValue = value;
            targetStat = stat;
        }
        public static void Clear()
        {
            currentPawn = null;
            overriddenValue = null;
            targetStat = null;
        }
    }

    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    public static class Patch_Thing_TakeDamage_IgnoreEMPResist
    {
        [HarmonyPrefix]
        public static void Prefix(Thing __instance, DamageInfo dinfo)
        {
            if (dinfo.Def != DamageDefOf.EMP) return;

            Pawn victimPawn = __instance as Pawn;
            if (victimPawn == null) return;

            Thing instigator = dinfo.Instigator;
            if (instigator == null) return;

            Pawn attackerPawn = instigator as Pawn; 
            bool attackerIgnoresResistance = false;
            if (attackerPawn != null)
            {
                if (attackerPawn.TryGetComp<CompIgnoresEMPResistance>() != null)
                {
                    attackerIgnoresResistance = true;
                }
            }

            if (attackerIgnoresResistance)
            {

                StatDef resistStat = dinfo.Def.stunResistStat;

                if (resistStat == null)
                {
                    return;
                }

                float effectiveResistanceOverride = 0f;
                EMPResistPenetrationContext.Set(victimPawn, effectiveResistanceOverride, resistStat);
            }
        }

        [HarmonyPostfix]
        public static void Postfix(Thing __instance, DamageInfo dinfo)
        {
            if (dinfo.Def == DamageDefOf.EMP)
            {
                if (EMPResistPenetrationContext.currentPawn == __instance as Pawn)
                {
                    EMPResistPenetrationContext.Clear();
                }
            }
        }
    }

    [HarmonyPatch(typeof(StatExtension), "GetStatValue", new Type[] { typeof(Thing), typeof(StatDef), typeof(bool), typeof(int) })]
    public static class Patch_StatExtension_GetStatValue_EMPResistOverride
    {
        [HarmonyPostfix]
        public static void Postfix(Thing __0, StatDef __1, ref float __result) 
        {
            if (__1 == EMPResistPenetrationContext.targetStat && __0 == EMPResistPenetrationContext.currentPawn && EMPResistPenetrationContext.overriddenValue.HasValue)
            {

                __result = EMPResistPenetrationContext.overriddenValue.Value;
            }
        }
    }
}