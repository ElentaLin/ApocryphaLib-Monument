using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public enum DamageApplicationMethod
    {
        Standard,      
        Concentrated,  
        Distributed    
    }
    public class ApocryphaLib_DamageProperties : DefModExtension
    {
        public bool isSmartDamage = false;

        public DamageApplicationMethod damageApplicationMethod = DamageApplicationMethod.Distributed;

        public float maxNominalDamagePerApplication = -1f;

        public bool prioritizeLethalMode = false;
    }
    public class DamagePenetrationProperties : DefModExtension
    {
        public float penetrationModifierOutside = 1.0f;

        public float penetrationModifierInside = 0.7f;
    }

    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    public static class Patch_Thing_TakeDamage
    {

        private static readonly List<BodyPartTagDef> lethalTags = new List<BodyPartTagDef>
    {
        BodyPartTagDefOf.ConsciousnessSource, 
        BodyPartTagDefOf.BloodPumpingSource,  
        BodyPartTagDefOf.BreathingSource,     
        BodyPartTagDefOf.BreathingPathway,    
        BodyPartTagDefOf.BloodFiltrationSource,
        BodyPartTagDefOf.MetabolismSource     
    };

        private static readonly List<BodyPartTagDef> debilitatingTags = new List<BodyPartTagDef>
    {
        BodyPartTagDefOf.BloodPumpingSource,  
        BodyPartTagDefOf.BreathingSource,     
        BodyPartTagDefOf.BreathingPathway,    
        BodyPartTagDefOf.BloodFiltrationSource, 
        BodyPartTagDefOf.MetabolismSource    
    };
        private static float GetEnergyCostToDestroy(Pawn pawn, BodyPartRecord part, DamageInfo dinfo)
        {

            DamagePenetrationProperties penetrationProps = dinfo.Def.GetModExtension<DamagePenetrationProperties>();

            float penetrationModifier;
            if (penetrationProps != null)
            {
                penetrationModifier = (part.depth == BodyPartDepth.Inside)
                    ? penetrationProps.penetrationModifierInside
                    : penetrationProps.penetrationModifierOutside;
            }
            else
            {
                penetrationModifier = (part.depth == BodyPartDepth.Inside) ? 0.7f : 1.0f;
            }

            if (penetrationModifier <= 0f) return float.MaxValue;

            float currentHealth = pawn.health.hediffSet.GetPartHealth(part);
            return currentHealth / penetrationModifier;
        }

        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Thing __instance, ref DamageInfo dinfo, ref DamageWorker.DamageResult __result)
        {
            
            if (__instance.GetType().Name == "VehiclePawn")
            {
                return true; 
            }

            var damageProps = dinfo.Def.GetModExtension<ApocryphaLib_DamageProperties>();
            if (dinfo.Def.GetModExtension<ApocryphaLib_DamageProperties>()?.isSmartDamage == true)
            {
                if (__instance is Pawn victim)
                {
                    var customResult = new DamageWorker.DamageResult();
                    if (!(dinfo.Def.Worker is DamageWorker_AddInjury worker)) return true;

                    float initialnominaldamagePoolForThisTarget = dinfo.Amount;
                    float nominaldamagePoolForThisTarget = dinfo.Amount;
                    float maxDamagePerApp = damageProps.maxNominalDamagePerApplication;
                    float totalDamageApplied = 0f;
                    DamageInfo localDinfo = dinfo;
                    List<BodyPartRecord> allDestroyableParts = victim.health.hediffSet.GetNotMissingParts()
                                                                   .Where(p => p.def.destroyableByDamage)
                                                                   .ToList();

                    List<BodyPartTagDef> targetTags = damageProps.prioritizeLethalMode ? lethalTags : debilitatingTags;

                    List<BodyPartRecord> lethalParts = allDestroyableParts
                        .Where(p =>
                            p == victim.RaceProps.body.corePart || 
                            p.def.tags.Any(tag => targetTags.Contains(tag))
                        )
                        .ToList();

                    List<BodyPartRecord> otherParts = allDestroyableParts.Except(lethalParts).ToList();

                    lethalParts = lethalParts.OrderBy(p => GetEnergyCostToDestroy(victim, p, localDinfo)).ToList();
                    otherParts = otherParts.OrderBy(p => GetEnergyCostToDestroy(victim, p, localDinfo)).ToList();

                    List<BodyPartRecord> orderedTargetParts = new List<BodyPartRecord>();
                    orderedTargetParts.AddRange(lethalParts);
                    orderedTargetParts.AddRange(otherParts);

                    switch (damageProps.damageApplicationMethod)
                    {
                        case DamageApplicationMethod.Concentrated:
                            foreach (BodyPartRecord targetPart in orderedTargetParts)
                            {
                                while (nominaldamagePoolForThisTarget > 0.01f && !victim.Dead)
                                {
                                    float currentPartHealth = victim.health.hediffSet.GetPartHealth(targetPart);
                                    if (currentPartHealth <= 0f) break;

                                    float nominaldamageCostForThisPart = GetEnergyCostToDestroy(victim, targetPart, dinfo);
                                    float nominaldamageToUse = Mathf.Min(nominaldamagePoolForThisTarget, nominaldamageCostForThisPart);
                                    if (maxDamagePerApp > 0f) { nominaldamageToUse = Mathf.Min(nominaldamageToUse, maxDamagePerApp); }
                                    if (nominaldamageToUse <= 0.01f) break;

                                    float penetrationModifier = (dinfo.Def.GetModExtension<DamagePenetrationProperties>()?.penetrationModifierInside ?? 0.7f);
                                    if (targetPart.depth == BodyPartDepth.Outside) penetrationModifier = (dinfo.Def.GetModExtension<DamagePenetrationProperties>()?.penetrationModifierOutside ?? 1.0f);
                                    float damageToApply = nominaldamageToUse * penetrationModifier;

                                    DamageInfo dinfoForPart = new DamageInfo(dinfo);
                                    dinfoForPart.SetAmount(damageToApply); 
                                    dinfoForPart.SetHitPart(targetPart);

                                    HMC_HarmonyMain.m_FinalizeAndAddInjury.Invoke(worker, new object[] { victim, damageToApply, dinfoForPart, customResult });

                                    float actualDamageDealt = (float)HMC_HarmonyMain.m_FinalizeAndAddInjury.Invoke(worker, new object[] { victim, damageToApply, dinfoForPart, customResult });
                                    totalDamageApplied += actualDamageDealt;
                                    nominaldamagePoolForThisTarget -= nominaldamageToUse;
                                }
                                if (nominaldamagePoolForThisTarget <= 0.01f || victim.Dead) break;
                            }
                            break;

                        case DamageApplicationMethod.Distributed:
                        default:
                            while (nominaldamagePoolForThisTarget > 0.01f && !victim.Dead)
                            {
                                bool damageAppliedThisPass = false;

                                foreach (BodyPartRecord targetPart in orderedTargetParts)
                                {
                                    if (nominaldamagePoolForThisTarget <= 0.01f || victim.Dead) break;

                                    float currentPartHealth = victim.health.hediffSet.GetPartHealth(targetPart); 
                                    if (currentPartHealth <= 0f) continue; 

                                    float nominaldamageCostForThisPart = GetEnergyCostToDestroy(victim, targetPart, dinfo);
                                    float nominaldamageToUse = Mathf.Min(nominaldamagePoolForThisTarget, nominaldamageCostForThisPart);
                                    if (maxDamagePerApp > 0f) { nominaldamageToUse = Mathf.Min(nominaldamageToUse, maxDamagePerApp); }
                                    if (nominaldamageToUse <= 0.01f) continue;

                                    float penetrationModifier = (dinfo.Def.GetModExtension<DamagePenetrationProperties>()?.penetrationModifierInside ?? 0.7f);
                                    if (targetPart.depth == BodyPartDepth.Outside) penetrationModifier = (dinfo.Def.GetModExtension<DamagePenetrationProperties>()?.penetrationModifierOutside ?? 1.0f);
                                    float damageToApply = nominaldamageToUse * penetrationModifier;

                                    DamageInfo dinfoForPart = new DamageInfo(dinfo);
                                    dinfoForPart.SetAmount(damageToApply);
                                    dinfoForPart.SetHitPart(targetPart);

                                    float actualDamageDealt = (float)HMC_HarmonyMain.m_FinalizeAndAddInjury.Invoke(worker, new object[] { victim, damageToApply, dinfoForPart, customResult });
                                    totalDamageApplied += actualDamageDealt;

                                    nominaldamagePoolForThisTarget -= nominaldamageToUse;

                                    if (actualDamageDealt > 0.01f)
                                    {
                                        damageAppliedThisPass = true;
                                    }
                                } 

                                if (!damageAppliedThisPass)
                                {
                                    break;
                                }
                            } 
                            break;
                    }

                    bool wasWounded = totalDamageApplied > 0f;

                    ImpactSoundUtility.PlayImpactSound(victim, dinfo.Def.impactSoundType, victim.Map);
                    if (wasWounded && !victim.Dead && dinfo.Def.ExternalViolenceFor(victim))
                    {
                        LifeStageUtility.PlayNearestLifestageSound(victim, (LifeStageAge ls) => ls.soundWounded, (GeneDef g) => g.soundWounded, (MutantDef m) => m.soundWounded);
                    }

                    if (wasWounded)
                    {
                        victim.Drawer.Notify_DamageApplied(dinfo);

                        EffecterDef damageEffecter = victim.RaceProps.FleshType.damageEffecter;
                        if (damageEffecter != null)
                        {
                            if (victim.health.woundedEffecter == null || victim.health.woundedEffecter.def != damageEffecter)
                            {
                                victim.health.woundedEffecter?.Cleanup();
                                victim.health.woundedEffecter = damageEffecter.Spawn();
                            }
                            victim.health.woundedEffecter.Trigger(victim, dinfo.Instigator ?? victim);
                        }
                    }

                    if (dinfo.Def.makesBlood && victim.health.CanBleed && wasWounded)
                    {
                        GenLeaving.DropFilthDueToDamage(victim, totalDamageApplied);
                    }

                    if (!victim.Destroyed && victim.FlammableNow && dinfo.Def.igniteChanceByTargetFlammability != null)
                    {
                        float flammability = victim.GetStatValue(StatDefOf.Flammability);
                        float finalIgniteChance = dinfo.Def.igniteChanceByTargetFlammability.Evaluate(flammability);

                        if (Rand.Chance(finalIgniteChance))
                        {
                            victim.TryAttachFire(0.4f, dinfo.Instigator);
                        }
                    }

                    if (dinfo.Instigator != null && dinfo.Weapon != null && dinfo.Weapon.IsRangedWeapon)
                    {
                        var battleLog = new BattleLogEntry_RangedImpact(dinfo.Instigator, victim, dinfo.IntendedTarget, dinfo.Weapon, null, null);
                        Find.BattleLog.Add(battleLog);
                        customResult.AssociateWithLog(battleLog);
                    }

                    __instance.PostApplyDamage(dinfo, totalDamageApplied);
                    customResult.totalDamageDealt = initialnominaldamagePoolForThisTarget - nominaldamagePoolForThisTarget;
                    __result = customResult;
                    return false;
                }

                else if (__instance is Building building)
                {
                    float damageToApply = Mathf.Min(dinfo.Amount, building.HitPoints);
                    building.HitPoints -= (int)damageToApply;

                    if (building.HitPoints <= 0)
                    {
                        building.Kill(dinfo);
                    }

                    DamageWorker.DamageResult customResult = new();
                    building.PostApplyDamage(dinfo, damageToApply);
                    customResult.totalDamageDealt = damageToApply;
                    __result = customResult;
                    return false;
                }
            }

            return true;
        }
    }
}