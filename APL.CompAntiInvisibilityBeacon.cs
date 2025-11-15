using RimWorld;
using Verse;
using System.Collections.Generic; 
using System.Linq; 
using UnityEngine;

namespace ApocryphaLib 
{
    public class CompProperties_BeaconPulse : CompProperties
    {
        public float range = 19.9f; 
        public float mentalStateRange = -1f; 
        public int delayTicks = 60;
        public HediffDef hediff;
        public EffecterDef effecterDef;
        public MentalStateDef mentalStateDefToApply = null;
        public MentalStateDef mentalStateDefForMechs = null;
        public int mentalStateDurationTicks = 600;
        public CompProperties_BeaconPulse()
        {
            compClass = typeof(CompBeaconPulse);
        }
        public override void ResolveReferences(ThingDef parentDef)
        {
            base.ResolveReferences(parentDef);
            if (mentalStateRange < 0f)
            {
                mentalStateRange = range;
            }
        }
    }
    public class CompBeaconPulse : ThingComp
    {
        public CompProperties_BeaconPulse Props => (CompProperties_BeaconPulse)props;
        private bool triggered = false; 
        private int ticksSinceSpawn = 0;
        public override void CompTick()
        {
            base.CompTick();

            if (triggered || !parent.Spawned)
            {
                return;
            }

            ticksSinceSpawn++;

            if (ticksSinceSpawn >= Props.delayTicks)
            {
                triggered = true;
                TriggerPulse();
            }
        }
        private void TriggerPulse()
        {
            Map map = parent.Map;
            IntVec3 position = parent.Position;
            float antiInvisRange = Props.range;
            float mentalStateRange = Props.mentalStateRange;

            HediffDef hediffToApply = Props.hediff;
            MentalStateDef defaultMentalState = Props.mentalStateDefToApply ?? MentalStateDefOf.Berserk;
            MentalStateDef mechMentalState = Props.mentalStateDefForMechs;
            int mentalStateDuration = Props.mentalStateDurationTicks;

            if (defaultMentalState == null || hediffToApply == null)
            if (Props.effecterDef != null) { Props.effecterDef.Spawn(position, map); }
            float maxRange = Mathf.Max(antiInvisRange, mentalStateRange);
            List<Thing> thingsInMaxRange = GenRadial.RadialDistinctThingsAround(position, map, maxRange, true).ToList();
            int pawnsAffectedMentalState = 0;
            int pawnsAffectedHediff = 0;

            for (int i = 0; i < thingsInMaxRange.Count; i++)
            {
                Pawn pawn = thingsInMaxRange[i] as Pawn;

                if (pawn != null && pawn.Spawned && !pawn.Dead)
                {
                    if (pawn.Faction != Faction.OfPlayer)
                    {
                        float distSq = pawn.Position.DistanceToSquared(position);

                        if (distSq <= mentalStateRange * mentalStateRange)
                        {
                            if (pawn.mindState?.mentalStateHandler != null && !pawn.InMentalState)
                            {
                                MentalStateDef stateToUse = pawn.RaceProps.IsMechanoid ? (mechMentalState ?? defaultMentalState) : defaultMentalState;
                                if (stateToUse != null)
                                {
                                    if (pawn.mindState.mentalStateHandler.TryStartMentalState(stateToUse, null, true, true, false, null, false, false))
                                    {
                                        pawnsAffectedMentalState++;
                                        if (pawn.mindState.mentalStateHandler.CurState != null && mentalStateDuration > 0)
                                        {
                                            pawn.mindState.mentalStateHandler.CurState.forceRecoverAfterTicks = mentalStateDuration;
                                        }
                                    }
                                    else
                                    {
                                    }
                                }
                            }
                            else
                            {
                            }
                        }

                        if (distSq <= antiInvisRange * antiInvisRange)
                        {
                            if (pawn.health != null)
                            {
                                pawn.health.AddHediff(hediffToApply);
                                pawnsAffectedHediff++;
                                if (pawn.IsPsychologicallyInvisible()) { pawn.Notify_BecameVisible(); }
                            }
                        }
                    }
                }
            }

            if (!parent.Destroyed) 
            {
                parent.Destroy(DestroyMode.Vanish);
            }
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref triggered, "triggered", false);
            Scribe_Values.Look(ref ticksSinceSpawn, "ticksSinceSpawn", 0);
        }
    }
}