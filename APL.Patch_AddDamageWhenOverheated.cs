using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(Verb_MeleeAttackDamage), "DamageInfosToApply")]
    public static class Patch_AddonDamageInfosToApply
    {
        public static IEnumerable<DamageInfo> Postfix(IEnumerable<DamageInfo> __result, Verb_MeleeAttackDamage __instance)
        {
            foreach (DamageInfo originalDinfo in __result)
            {
                yield return originalDinfo;
            }

            Verb verb = __instance;
            CompWeaponHeat heatComp = verb.EquipmentSource?.GetComp<CompWeaponHeat>();

            if (heatComp == null || !heatComp.IsOverheated || !heatComp.Props.addonDamageWhenOverheated || heatComp.Props.addonDamageDef == null)
            {
                yield break;
            }

            float addonDamageAmount = heatComp.Props.addonDamageAmount;
            float addonDamageArmorPenetration = heatComp.Props.addonDamageArmorPenetration;

            if (addonDamageAmount <= 0f)
            {
                yield break;
            }

            DamageInfo addonDinfo = new DamageInfo(
                heatComp.Props.addonDamageDef, 
                addonDamageAmount,
                addonDamageArmorPenetration,
                -1f,
                verb.Caster,
                null,
                verb.EquipmentSource?.def
            );

            yield return addonDinfo;
        }
    }
}