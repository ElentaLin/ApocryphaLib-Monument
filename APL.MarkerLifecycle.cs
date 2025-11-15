using Verse;

namespace ApocryphaLib
{
    public class CompProperties_MarkerLifecycle : CompProperties
    {
        public int lifeTicks = 30;
        public CompProperties_MarkerLifecycle()
        {
            this.compClass = typeof(CompMarkerLifecycle);
        }
    }
    public class CompMarkerLifecycle : ThingComp
    {
        public CompProperties_MarkerLifecycle Props => (CompProperties_MarkerLifecycle)this.props;
        private int ticksLeft;
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            this.ticksLeft = this.Props.lifeTicks;
        }
        public override void CompTick()
        {
            base.CompTick();
            this.ticksLeft--;
            if (this.ticksLeft <= 0)
            {
                this.parent.Destroy();
            }
        }
    }
}