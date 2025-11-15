using Verse;

namespace ApocryphaLib
{

    public class DroneSlot : IExposable
    {
        public Hediff sourceLPCHediff;
        public DroneSlotState currentState;
        public int progressTicks;
        public Pawn deployedPawn;

        private HediffComp_LPC _cachedLPC;
        public HediffComp_LPC SourceLPCComp
        {
            get
            {
                if (sourceLPCHediff == null || sourceLPCHediff.pawn == null || sourceLPCHediff.pawn.Dead)
                {
                    return null;
                }

                if (_cachedLPC == null)
                {
                    _cachedLPC = sourceLPCHediff.TryGetComp<HediffComp_LPC>();
                }
                return _cachedLPC;
            }
        }
        public DroneSlot() { }
        public DroneSlot(Hediff lpcHediff)
        {
            this.sourceLPCHediff = lpcHediff;
            this.currentState = DroneSlotState.Destroyed;
            this.progressTicks = 0;
            this.deployedPawn = null;
        }

        public void ExposeData()
        {
            Scribe_References.Look(ref this.sourceLPCHediff, "sourceLPCHediff");
            Scribe_References.Look(ref this.deployedPawn, "deployedPawn");
            Scribe_Values.Look(ref this.currentState, "currentState", DroneSlotState.Destroyed);
            Scribe_Values.Look(ref this.progressTicks, "progressTicks", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                _cachedLPC = null;
            }
        }
    }
}