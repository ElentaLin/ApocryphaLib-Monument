using RimWorld;     
using Verse;        

namespace ApocryphaLib 
{
    public class CompProperties_AbilitySpawnBeacon : CompProperties_AbilityEffect
    {
        public ThingDef beaconDef;
        public CompProperties_AbilitySpawnBeacon()
        {
            compClass = typeof(CompAbilityEffect_SpawnBeacon);
        }
    }
    public class CompAbilityEffect_SpawnBeacon : CompAbilityEffect
    {
        public new CompProperties_AbilitySpawnBeacon Props => (CompProperties_AbilitySpawnBeacon)props;
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Map map = parent.pawn.Map;
            IntVec3 cell = target.Cell;
            if (Props.beaconDef != null)
            {
                Thing beacon = ThingMaker.MakeThing(Props.beaconDef);
                beacon.SetFaction(parent.pawn.Faction);
                GenSpawn.Spawn(beacon, cell, map, Rot4.North);
            }
            else
            {
            }
        }
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            Map map = parent.pawn.Map;
            IntVec3 cell = target.Cell;
            if (!cell.InBounds(map))
            {
                return false;
            }
            AcceptanceReport acceptanceReport = GenConstruct.CanPlaceBlueprintAt(Props.beaconDef, cell, Rot4.North, map, false, null);
            if (!acceptanceReport.Accepted) 
            {
                if (throwMessages && !acceptanceReport.Reason.NullOrEmpty()) 
                {
                    Messages.Message(acceptanceReport.Reason, MessageTypeDefOf.RejectInput, historical: false);
                }
                return false; 
            }
            return base.Valid(target, throwMessages);
        }
    }
}