using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_DynamicWarmup : CompProperties
    {
        public float multiplierAtMinRange = 0.1f;

        public float maxRangePercentForReduction = 0.25f;

        public CompProperties_DynamicWarmup()
        {
            compClass = typeof(CompDynamicWarmup);
        }
    }
    public class CompDynamicWarmup : ThingComp
    {
        public CompProperties_DynamicWarmup Props => (CompProperties_DynamicWarmup)props;
    }

    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(Verb), "get_WarmupTime")]
    public static class Verb_get_WarmupTime_Patch
    {
        private static readonly Dictionary<Verb, float> originalWarmupTimes = new Dictionary<Verb, float>();
        public static void Prefix(Verb __instance)
        {
            var comp = __instance.EquipmentSource?.GetComp<CompDynamicWarmup>();
            if (comp == null)
            {
                return;
            }
            originalWarmupTimes[__instance] = __instance.verbProps.warmupTime;
        }

        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Verb __instance, ref float __result)
        {
            if (!originalWarmupTimes.TryGetValue(__instance, out float panelWarmupTime))
            {
                originalWarmupTimes.Remove(__instance);
                return;
            }

            originalWarmupTimes.Remove(__instance);

            var comp = __instance.EquipmentSource?.GetComp<CompDynamicWarmup>();
            if (comp == null || __instance.Caster == null || __instance.CurrentTarget == null || !__instance.CurrentTarget.IsValid)
            {
                return;
            }

            float effectiveRange = __instance.EffectiveRange;
            float dynamicMaxRange = effectiveRange * comp.Props.maxRangePercentForReduction;

            if (dynamicMaxRange <= 0f)
            {
                __result = Mathf.Min(__result, panelWarmupTime);
                return;
            }

            float distance = __instance.Caster.Position.DistanceTo(__instance.CurrentTarget.Cell);

            if (distance < dynamicMaxRange)
            {
                float multiplier = Mathf.Lerp(comp.Props.multiplierAtMinRange, 1.0f, distance / dynamicMaxRange);
                float desiredWarmupTime = panelWarmupTime * multiplier;

                __result = Mathf.Min(__result, desiredWarmupTime);
            }
            else
            {
                __result = Mathf.Min(__result, panelWarmupTime);
            }

            Pawn caster = __instance.CasterPawn;
            if (caster != null && SafetyOverridesUtility.IsActive(caster))
            {
                __result *= 0.5f;
            }
        }

        [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.AdjustedCooldownTicks))]
        public static class VerbProperties_AdjustedCooldownTicks_Patch
        {
            private static readonly Dictionary<Verb, float> originalCooldownTimes = new Dictionary<Verb, float>();

            [HarmonyPriority(Priority.First)]
            public static void Prefix(VerbProperties __instance, Verb ownerVerb)
            {
                var comp = ownerVerb.EquipmentSource?.GetComp<CompDynamicWarmup>();
                if (comp == null || __instance.IsMeleeAttack)
                {
                    return;
                }

                originalCooldownTimes[ownerVerb] = __instance.defaultCooldownTime.SecondsToTicks();
            }

            [HarmonyPriority(Priority.Last)]
            public static void Postfix(ref int __result, Verb ownerVerb)
            {
                if (ownerVerb.verbProps.IsMeleeAttack)
                {
                    originalCooldownTimes.Remove(ownerVerb);
                    return;
                }

                if (!originalCooldownTimes.TryGetValue(ownerVerb, out float panelCooldownTicks))
                {
                    originalCooldownTimes.Remove(ownerVerb);
                    return;
                }

                originalCooldownTimes.Remove(ownerVerb);

                __result = Mathf.Min(__result, (int)panelCooldownTicks);

                Pawn caster = ownerVerb.CasterPawn;
                var comp = ownerVerb.EquipmentSource?.GetComp<CompDynamicWarmup>();
                if (caster != null && comp != null && SafetyOverridesUtility.IsActive(caster))
                {
                    __result = Mathf.Max(1, (int)(__result * 0.5f));
                }

                if (__result < 1)
                {
                    __result = 1;
                }
            }
        }
    }
}
