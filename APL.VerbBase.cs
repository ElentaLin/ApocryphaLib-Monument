using RimWorld;
using System.Linq;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_DamagePool : CompProperties
    {
        public CompProperties_DamagePool() { compClass = typeof(Comp_DamagePool); }
    }
    public class Comp_DamagePool : ThingComp
    {
        public float currentEnergy;

        public bool isFiringSequenceActive = false;
        public void ExposeData()
        {
            Scribe_Values.Look(ref currentEnergy, "currentEnergy", 0f);
            Scribe_Values.Look(ref isFiringSequenceActive, "isFiringSequenceActive", false);
        }
    }
    public class CompProperties_MinovskyUltracompactFusionReactor : CompProperties
    {
        public CompProperties_MinovskyUltracompactFusionReactor()
        {
            compClass = typeof(CompMinovskyUltracompactFusionReactor);
        }
    }
    public class CompMinovskyUltracompactFusionReactor : ThingComp { }
    public abstract class Verb_HMC_Base : Verb_Shoot, IVerb
    {
        protected VerbProperties_HMC HMCProps => this.verbProps as VerbProperties_HMC;
        protected Comp_DamagePool DamagePool => this.EquipmentSource?.GetComp<Comp_DamagePool>();
        protected CompWeaponHeat HeatComp => this.EquipmentSource?.GetComp<CompWeaponHeat>();
        protected float panelDamage_cached;
        protected float panelArmorPenetration_cached;
        protected Vector3 lockedOnDirection;
        protected Vector3 firingOrigin;
        protected bool IsValidCaster()
        {
            if (this.CasterPawn == null) return true;
            return this.CasterPawn.GetComp<CompMinovskyUltracompactFusionReactor>() != null;
        }
        public override bool Available()
        {
            if (!base.Available()) return false;
            if (HeatComp != null && !HeatComp.IsOperable) return false;
            return true;
        }
        public override void Reset()
        {
            base.Reset();
            Comp_DamagePool pool = this.DamagePool;
            if (pool != null && pool.isFiringSequenceActive)
            {
                pool.currentEnergy = 0f;
                pool.isFiringSequenceActive = false;
            }
        }
        protected Pawn FindNextTargetInLockedCone(Pawn caster, Thing lastTarget)
        {
            float range = this.verbProps.range;
            float maxAngleDeviation = HMCProps?.shootingConeScanAngle ?? 15f;

            return caster.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != null && p != caster && p != lastTarget && !p.Dead && !p.Downed && p.HostileTo(caster.Faction) && p.Position.DistanceTo(caster.Position) <= range && this.CanHitTarget(p) && Vector3.Angle((p.DrawPos - this.firingOrigin).Yto0().normalized, this.lockedOnDirection) <= maxAngleDeviation)
                .OrderBy(p => Vector3.Angle((p.DrawPos - this.firingOrigin).Yto0().normalized, this.lockedOnDirection))
                .FirstOrDefault();
        }
        protected float GetArmorRating(Pawn pawn, DamageDef damageDef)
        {
            if (pawn == null || damageDef?.armorCategory == null) return 0f;
            return pawn.GetStatValue(damageDef.armorCategory.armorRatingStat);
        }
        protected void FireOnce(Thing target, float energyCap, out float energyConsumed)
        {
            energyConsumed = 0f;
            if (target == null) return;

            Comp_DamagePool pool = DamagePool;
            if (pool == null || pool.currentEnergy <= 0.01f) return;

            float energyToUse = (energyCap > 0) ? Mathf.Min(pool.currentEnergy, energyCap) : pool.currentEnergy;
            DamageDef activeDamageDef = this.verbProps.defaultProjectile.projectile.damageDef;

            if (target is Pawn victim && target.GetType().Name != "VehiclePawn")
            {
                float distance = (target.Position - this.Caster.Position).LengthHorizontal;
                float distanceFactor = -0.1f * Mathf.Pow(Mathf.Clamp01(distance / this.EffectiveRange), 2) - 0.15f * Mathf.Clamp01(distance / this.EffectiveRange) + 1.1f;
                float targetArmor = GetArmorRating(victim, activeDamageDef);
                float armorFactor = Mathf.Clamp(Mathf.Pow((targetArmor > 0.01f) ? (this.panelArmorPenetration_cached / targetArmor) : 100f, 0.75f), 0.5f, 1.25f);
                float targetFactor = Mathf.Clamp(victim.GetStatValue(StatDefOf.IncomingDamageFactor), 0.8f, 1.2f);
                float finalCoefficient = (distanceFactor * 0.3f) + (armorFactor * 0.35f) + (targetFactor * 0.35f);

                float overkillDamage = energyToUse * finalCoefficient;
                DamageInfo dinfo = new DamageInfo(activeDamageDef, overkillDamage, 999f, -1f, this.CasterPawn, null, this.EquipmentSource.def);
                DamageWorker.DamageResult result = target.TakeDamage(dinfo);
                energyConsumed = (finalCoefficient > 0.01f) ? (result.totalDamageDealt / finalCoefficient) : result.totalDamageDealt;
            }
            else if (target is Building building)
            {
                float buildingMultiplier = (building.def.passability == Traversability.Impassable) ? activeDamageDef.buildingDamageFactorImpassable : activeDamageDef.buildingDamageFactorPassable;
                float distance = (target.Position - this.Caster.Position).LengthHorizontal;
                float distanceFactor = -0.1f * Mathf.Pow(Mathf.Clamp01(distance / this.EffectiveRange), 2) - 0.15f * Mathf.Clamp01(distance / this.EffectiveRange) + 1.1f;
                float finalBuildingMultiplier = buildingMultiplier * distanceFactor;

                float overkillDamage = energyToUse * finalBuildingMultiplier;
                DamageInfo dinfo = new DamageInfo(activeDamageDef, overkillDamage, this.panelArmorPenetration_cached, -1f, this.CasterPawn, null, this.EquipmentSource.def);
                DamageWorker.DamageResult result = target.TakeDamage(dinfo);
                energyConsumed = (finalBuildingMultiplier > 0.01f) ? (result.totalDamageDealt / finalBuildingMultiplier) : result.totalDamageDealt;
            }
            else 
            {
                float damageToApply = Mathf.Min(energyToUse, this.panelDamage_cached);
                DamageInfo dinfo = new DamageInfo(activeDamageDef, damageToApply, this.panelArmorPenetration_cached, -1f, this.CasterPawn, null, this.EquipmentSource.def);
                target.TakeDamage(dinfo);
                energyConsumed = damageToApply;
            }

            energyConsumed = Mathf.Min(energyConsumed, pool.currentEnergy);
            pool.currentEnergy -= energyConsumed;
            HeatComp?.AddHeat(energyConsumed);

            if (this.verbProps.defaultProjectile?.projectile.beamMoteDef != null)
            {
                MoteMaker.MakeInteractionOverlay(this.verbProps.defaultProjectile.projectile.beamMoteDef, this.Caster, new TargetInfo(target), (this.verbProps.defaultProjectile.projectile.beamStartOffset * (target.DrawPos - this.Caster.DrawPos).Yto0().normalized), Vector3.zero);
            }
        }
    }
}