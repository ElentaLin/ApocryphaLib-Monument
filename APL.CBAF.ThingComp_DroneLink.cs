using RimWorld;
using Verse;
using Verse.Sound;

namespace ApocryphaLib
{
    public class ThingComp_DroneLink : ThingComp
    {
        public Pawn mothership;
        private int recallTicksRemaining = -1;
        private const int RecallDurationTicks = 60; 
        public void InitiateRecall()
        {
            if (this.recallTicksRemaining == -1)
            {
                this.recallTicksRemaining = RecallDurationTicks;
            }
        }
        public override void CompTick()
        {
            base.CompTick();

            if (recallTicksRemaining > 0)
            {
                Pawn pawn = this.parent as Pawn;
                CompMechPowerCell powerCell = pawn.GetComp<CompMechPowerCell>();

                if (pawn==null || pawn.Dead || pawn.Destroyed || !pawn.Spawned || pawn.Downed || (powerCell != null && powerCell.PowerTicksLeft <= 0))
                {
                    this.recallTicksRemaining = -1;
                    return;
                }

                this.recallTicksRemaining--;

                if (this.recallTicksRemaining == 0)
                {
                    if (pawn.Map != null) 
                    {
                        FleckMaker.Static(pawn.Position, pawn.Map, FleckDefOf.PsycastSkipFlashEntry);
                        SoundDefOf.Psycast_Skip_Entry.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
                    }
                    Recall(); 
                    this.parent.Destroy(DestroyMode.Vanish); 
                }
            }
        }
        public void Recall()
        {
            if (mothership != null && !mothership.Dead && mothership.health != null)
            {
                var deckLogic = mothership.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck"))?.TryGetComp<HediffComp_DroneDeckLogic>();
                deckLogic?.Notify_DroneRecalled(this.parent as Pawn);
            }
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref this.mothership, "mothership");
            Scribe_Values.Look(ref this.recallTicksRemaining, "recallTicksRemaining", -1);
        }
    }
    public class CompProperties_DroneLink : CompProperties
    {
        public CompProperties_DroneLink()
        {
            this.compClass = typeof(ThingComp_DroneLink);
        }
    }
}
