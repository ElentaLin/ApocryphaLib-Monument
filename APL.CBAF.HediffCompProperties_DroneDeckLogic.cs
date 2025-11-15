using Verse;

namespace ApocryphaLib
{
    public class HediffCompProperties_DroneDeckLogic : HediffCompProperties
    {
        public ThingDef resourceDef;
        public float resourceCapacity = 600f;

        public HediffCompProperties_DroneDeckLogic()
        {
            this.compClass = typeof(HediffComp_DroneDeckLogic);
        }
    }
}
