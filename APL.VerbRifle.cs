using RimWorld;
using Verse;
using Verse.AI;

namespace ApocryphaLib
{
    public class Verb_Rifle_HMC : Verb_HMC_Base
    {
        private bool isFiringSequenceInitialized = false;
        public override void BurstingTick()
        {
            base.BurstingTick();
            Job curJob = this.CasterPawn?.CurJob;
            if (curJob != null && curJob.def != JobDefOf.AttackStatic && curJob.def != JobDefOf.Wait_Combat && curJob.def != JobDefOf.Wait_MaintainPosture)
            {
                int cooldownTicks = this.verbProps.AdjustedCooldownTicks(this, this.CasterPawn);
                this.CasterPawn.stances.SetStance(new Stance_Cooldown(cooldownTicks, this.currentTarget, this));
                this.Reset();
            }
        }
        public override void WarmupComplete()
        {
            isFiringSequenceInitialized = false; 
            InitializeFiringSequence();
            base.WarmupComplete();
        }
        private void InitializeFiringSequence()
        {
            if (isFiringSequenceInitialized) return;

            Comp_DamagePool pool = this.DamagePool;
            if (pool != null)
            {
                this.panelDamage_cached = this.verbProps.defaultProjectile.projectile.GetDamageAmount(this.EquipmentSource);
                this.panelArmorPenetration_cached = this.verbProps.defaultProjectile.projectile.GetArmorPenetration(this.EquipmentSource);
                int burstCountForEnergy = (HMCProps != null && HMCProps.totalEnergyBurstCount > 0) ? HMCProps.totalEnergyBurstCount : 1;
                pool.currentEnergy = this.panelDamage_cached * burstCountForEnergy;
                pool.isFiringSequenceActive = true;
            }
            this.firingOrigin = this.Caster.DrawPos;
            this.lockedOnDirection = (this.currentTarget.CenterVector3 - this.firingOrigin).Yto0().normalized;
            isFiringSequenceInitialized = true;
        }
        protected override bool TryCastShot()
        {
            if (!isFiringSequenceInitialized)
            {
                InitializeFiringSequence();
            }

            Comp_DamagePool pool = this.DamagePool;
            CompWeaponHeat heat = this.HeatComp;

            if (pool == null || heat == null || pool.currentEnergy <= 0.01f || heat.IsOverheated)
            {
                this.Reset(); 
                return false;
            }

            Thing finalTarget = this.currentTarget.Thing;
            if (finalTarget == null || finalTarget.Destroyed || (finalTarget is Pawn p && p.Dead))
            {
                Pawn nextTarget = FindNextTargetInLockedCone(this.CasterPawn, finalTarget);
                if (nextTarget != null)
                {
                    this.currentTarget = new LocalTargetInfo(nextTarget);
                    finalTarget = nextTarget;
                }
                else
                {
                    this.Reset();
                    return false; 
                }
            }

            float energyCap = (HMCProps.RifleEnergyCapMultiplier > 0) ? panelDamage_cached * HMCProps.RifleEnergyCapMultiplier : -1f;
            FireOnce(finalTarget, energyCap, out _);

            return true; 
        }
        public override void Reset()
        {
            base.Reset();
            isFiringSequenceInitialized = false;
        }
    }
}