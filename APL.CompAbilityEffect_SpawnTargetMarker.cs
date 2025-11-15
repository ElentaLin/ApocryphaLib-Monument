using RimWorld;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_AbilityTargetMarker : AbilityCompProperties
    {
        public ThingDef markerDef;     
        public ThingDef markerDefAlt;   
        public int spawnInterval = 30;  
        public CompProperties_AbilityTargetMarker()
        {
            this.compClass = typeof(CompAbilityTargetMarker);
        }
    }

    public class CompAbilityTargetMarker : AbilityComp
    {
        public CompProperties_AbilityTargetMarker Props => (CompProperties_AbilityTargetMarker)this.props;
        private int spawnCounter = 0;
        public override void CompTick()
        {
            base.CompTick();

            if (!this.parent.verb.WarmingUp)
            {
                spawnCounter = 0;
                return;
            }

            if (this.parent.verb.CurrentTarget.IsValid &&
                this.parent.pawn.IsHashIntervalTick(this.Props.spawnInterval))
            {
                ThingDef markerToSpawn = (spawnCounter % 2 == 0) ? this.Props.markerDef : this.Props.markerDefAlt;

                if (markerToSpawn != null)
                {
                    GenSpawn.Spawn(markerToSpawn, this.parent.verb.CurrentTarget.Cell, this.parent.pawn.Map);
                }

                spawnCounter++;
            }
        }
    }
}