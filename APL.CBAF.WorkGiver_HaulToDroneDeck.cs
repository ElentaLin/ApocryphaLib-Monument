using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using System.Collections.Generic;
using System.Linq;

namespace ApocryphaLib
{
    public class WorkGiver_HaulToDroneDeck : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            return pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction);
        }
        private HediffComp_DroneDeckLogic GetValidComp(Pawn pawn, Thing t)
        {
            Pawn motherShip = t as Pawn;
            if (motherShip == null || !motherShip.Spawned || motherShip.Downed)
            {
                return null;
            }

            var comp = motherShip.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck"))?.TryGetComp<HediffComp_DroneDeckLogic>();

            if (comp == null || comp.AmountToAutofill <= 0)
            {
                return null;
            }

            if (!comp.allowResupply)
            {
                return null;
            }

            return comp;
        }
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var comp = GetValidComp(pawn, t);
            if (comp == null)
            {
                return false;
            }

            if (!pawn.CanReserve(t, 1, -1, null, forced))
            {
                return false;
            }

            return !HaulAIUtility.FindFixedIngredientCount(pawn, comp.Props.resourceDef, comp.AmountToAutofill).NullOrEmpty();
        }
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            var comp = GetValidComp(pawn, t);
            if (comp == null)
            {
                return null;
            }

            int amountToHaul = comp.AmountToAutofill;
            List<Thing> resources = HaulAIUtility.FindFixedIngredientCount(pawn, comp.Props.resourceDef, amountToHaul);

            if (!resources.NullOrEmpty())
            {
                Job job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("APL_HaulToDroneDeck"), resources[0], t);
                job.count = Mathf.Min(resources[0].stackCount, amountToHaul);
                job.targetQueueB = (from i in resources.Skip(1) select new LocalTargetInfo(i)).ToList();
                return job;
            }
            return null;
        }
    }
}
