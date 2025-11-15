using Fortified;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(JobDriver_ApplyModification), "ModificationForPawn")]
    public static class Patch_JobDriver_ApplyModification_ModificationForPawn
    {
        public static bool Prefix(JobDriver_ApplyModification __instance, Pawn p)
        {
            Thing item = __instance.job.GetTarget(TargetIndex.B).Thing;
            if (item == null) return true;

            CompTargetable_AddHediffOnTarget comp = item.TryGetComp<CompTargetable_AddHediffOnTarget>();
            if (comp == null) return true;

            HediffDef hediffDefToApply = comp.Props.hediffDef;

            Hediff hediff = p.health.hediffSet.GetFirstHediffOfDef(hediffDefToApply);
            bool isUpgrade = (hediff != null);

            if (isUpgrade)
            {
                if (hediff is Hediff_Level hediff_Level)
                {
                    hediff_Level.ChangeLevel(1);
                    comp.Props.soundDef.PlayOneShot(SoundInfo.InMap(p));
                    Messages.Message("FFF.Message.Modification.Applied".Translate(p), p, MessageTypeDefOf.PositiveEvent);
                    return false;
                }
                return true;
            }
            return true;
        }
    }
}
