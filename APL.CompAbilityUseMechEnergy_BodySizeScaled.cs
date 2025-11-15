using RimWorld;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_AbilityUseMechEnergy_BodySizeScaled : CompProperties_AbilityEffect
    {
        public float baseEnergyCost = 0f;
        public float bodySizeMultiplier = 1f;
        public bool useFixedCost = false;

        public CompProperties_AbilityUseMechEnergy_BodySizeScaled()
        {
            this.compClass = typeof(CompAbilityUseMechEnergy_BodySizeScaled);
        }
    }
    public class CompAbilityUseMechEnergy_BodySizeScaled : CompAbilityEffect
    {
        public new CompProperties_AbilityUseMechEnergy_BodySizeScaled Props
        {
            get
            {
                return (CompProperties_AbilityUseMechEnergy_BodySizeScaled)this.props;
            }
        }
        private Pawn Pawn => this.parent.pawn;
        private Need_MechEnergy Energy => Pawn?.needs?.energy;
        private float CurrentEnergyCost
        {
            get
            {
                if (Props.useFixedCost)
                {
                    return Props.baseEnergyCost;
                }

                float bodySize = 1f; 
                if (Pawn != null)
                {
                    bodySize = Pawn.BodySize;
                }
                return Props.baseEnergyCost * bodySize * Props.bodySizeMultiplier;
            }
        }
        public override string ExtraTooltipPart()
        {
            float cost = this.CurrentEnergyCost;

            if (cost == 0f)
            {
                return "ApocryphaLib.AbilityMechEnergyCost_None".Translate();
            }

            return "ApocryphaLib.AbilityMechEnergyCost_Calculated".Translate(cost.ToStringPercent());
        }
        public override bool GizmoDisabled(out string reason)
        {
            var energyNeed = this.Energy;

            if (energyNeed == null)
            {
                reason = "ApocryphaLib.NoMechEnergy".Translate();
                return true;
            }

            float cost = this.CurrentEnergyCost; 
            if (energyNeed.CurLevelPercentage < cost)
            {
                reason = "ApocryphaLib.NoMechEnergy".Translate();
                return true;
            }

            reason = null;
            return false;
        }
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            if (this.Energy != null)
            {
                float cost = this.CurrentEnergyCost; 
                this.Energy.CurLevelPercentage -= cost;
            }
        }
    }
}
