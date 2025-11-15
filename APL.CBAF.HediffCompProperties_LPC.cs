using Verse;

namespace ApocryphaLib
{
    public class HediffCompProperties_LPC : HediffCompProperties
    {
        public PawnKindDef dronePawnKind;
        public int manufacturingTimeTicks = 1200; 
        public int rearmTimeTicks = 300; 
        public float manufacturingEnergyCostPerTick = 0.0125f; 
        public int ammoCount = 10;
        public float manufacturingResourceCost = 0f;

        public HediffCompProperties_LPC()
        {
            this.compClass = typeof(HediffComp_LPC);
        }
    }
}
