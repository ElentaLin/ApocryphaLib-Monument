using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using System.Collections.Generic;

namespace ApocryphaLib
{
    public class JobDriver_HaulToDroneDeck : JobDriver
    {
        protected const TargetIndex CarryThingIndex = TargetIndex.A;
        public const TargetIndex DestIndex = TargetIndex.B;
        public Thing ThingToCarry => (Thing)job.GetTarget(TargetIndex.A);
        public Pawn ContainerPawn => (Pawn)job.GetTarget(TargetIndex.B); 
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed)) return false;
            if (!pawn.Reserve(job.GetTarget(TargetIndex.B), job, 1, 1, null, errorOnFailed)) return false;
            pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.A), job);
            return true;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOnDestroyedOrNull(TargetIndex.B);
            this.FailOn(() => (ContainerPawn.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck")) == null));

            Toil getToHaulTarget = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch, true);
            Toil startCarryingThing = Toils_Haul.StartCarryThing(TargetIndex.A, false, true, false, true, true);
            Toil carryToContainer = Toils_Haul.CarryHauledThingToContainer();

            yield return getToHaulTarget;
            yield return startCarryingThing;
            yield return Toils_Haul.JumpIfAlsoCollectingNextTargetInQueue(getToHaulTarget, TargetIndex.A);
            yield return carryToContainer;

            Toil depositResource = new Toil();
            depositResource.initAction = delegate
            {
                Pawn haulerPawn = this.pawn;
                Thing resource = this.ThingToCarry;
                Pawn motherShip = this.ContainerPawn;

                var comp = motherShip.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck"))?.TryGetComp<HediffComp_DroneDeckLogic>();

                if (comp != null)
                {
                    comp.AddResource(resource.stackCount);
                    haulerPawn.carryTracker.innerContainer.Remove(resource);
                    resource.Destroy();
                }
            };
            yield return depositResource;
        }
    }
}
