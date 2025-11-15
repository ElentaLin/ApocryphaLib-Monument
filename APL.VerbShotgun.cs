using Verse;

namespace ApocryphaLib
{
    public class Verb_Shotgun_HMC : Verb_HMC_Base
    {
        protected override bool TryCastShot()
        {
            if (this.burstShotsLeft < this.verbProps.burstShotCount)
            {
                return false;
            }

            Comp_DamagePool pool = this.DamagePool;
            CompWeaponHeat heat = this.HeatComp;
            if (pool == null || heat == null) return false;

            pool.isFiringSequenceActive = true;
            this.panelDamage_cached = this.verbProps.defaultProjectile.projectile.GetDamageAmount(this.EquipmentSource);
            int burstCountForEnergy = (HMCProps != null && HMCProps.totalEnergyBurstCount > 0) ? HMCProps.totalEnergyBurstCount : 1;
            pool.currentEnergy = this.panelDamage_cached * burstCountForEnergy;
            this.panelArmorPenetration_cached = this.verbProps.defaultProjectile.projectile.GetArmorPenetration(this.EquipmentSource);
            this.firingOrigin = this.Caster.DrawPos;
            this.lockedOnDirection = (this.currentTarget.CenterVector3 - this.firingOrigin).Yto0().normalized;

            Thing currentTargetForShot = this.currentTarget.Thing;

            for (int i = 0; i < this.BurstShotCount; i++)
            {
                if (pool.currentEnergy <= 0.01f || heat.IsOverheated) break;

                if (currentTargetForShot == null || currentTargetForShot.Destroyed || (currentTargetForShot is Pawn p && p.Dead))
                {
                    currentTargetForShot = FindNextTargetInLockedCone(this.CasterPawn, currentTargetForShot);
                    if (currentTargetForShot == null) break;
                }

                float energyCap = (HMCProps.ShotgunEnergyCapMultiplier > 0)
                                    ? panelDamage_cached * HMCProps.ShotgunEnergyCapMultiplier
                                    : -1f; 

                FireOnce(currentTargetForShot, energyCap, out _);
            }

            this.Reset();
            base.lastShotTick = Find.TickManager.TicksGame;
            return true;
        }
    }
}