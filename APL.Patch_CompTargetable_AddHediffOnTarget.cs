using Fortified;
using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_AddHediff : CompProperties_AddHediffOnTarget
    {
        public float minBodySize = 0f;
        public float maxBodySize = 999f;
        public List<ThingDef> targetBlacklist = null;
        public CompProperties_AddHediff()
        {
            this.compClass = typeof(CompTargetable_AddHediffOnTarget);
        }
    }

    [HarmonyPatch(typeof(CompTargetable_AddHediffOnTarget), nameof(CompTargetable_AddHediffOnTarget.DoEffect))]
    public static class Patch_CompTargetable_DoEffect
    {
        private static FieldInfo selectedTargetField = AccessTools.Field(typeof(CompTargetable), "selectedTarget");

        public static bool Prefix(CompTargetable_AddHediffOnTarget __instance, Pawn usedBy)
        {

            if (__instance.Props is CompProperties_AddHediff ourProps)
            {

                Thing selectedTargetThing = (Thing)selectedTargetField.GetValue(__instance);
                Pawn targetMech = selectedTargetThing as Pawn;

                if (targetMech == null)
                {
                    return true;
                }

                if (ourProps.targetBlacklist != null && ourProps.targetBlacklist.Contains(targetMech.def))
                {
                    Messages.Message("Modification_TargetBlacklisted".Translate(targetMech.LabelShort), MessageTypeDefOf.NeutralEvent);
                    return false; 
                }
                if (targetMech.BodySize > ourProps.maxBodySize)
                {
                    Messages.Message(
                        "Modification_BodySizeTooLarge".Translate(
                            targetMech.LabelShort,
                            ourProps.maxBodySize.ToString("F1"),
                            targetMech.BodySize.ToString("F1")
                        ),
                        MessageTypeDefOf.NeutralEvent
                    );
                    return false;
                }
                if (targetMech.BodySize < ourProps.minBodySize)
                {
                    Messages.Message(
                        "Modification_BodySizeTooSmall".Translate(
                            targetMech.LabelShort,
                            ourProps.minBodySize.ToString("F1"),
                            targetMech.BodySize.ToString("F1")
                        ),
                        MessageTypeDefOf.NeutralEvent
                    );
                    return false;
                }

                HediffDef hediffDefToApply = __instance.Props.hediffDef;
                bool isLPC = hediffDefToApply.HasComp(typeof(ApocryphaLib.HediffComp_LPC));

                if (isLPC)
                {
                    int deckLevel = 0;
                    Hediff deckHediff = targetMech.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck"));
                    if (deckHediff is Hediff_Level deckHediffLevel)
                    {
                        deckLevel = (int)deckHediffLevel.level;
                    }

                    int totalLPCLevel = 0;
                    List<Hediff> allHediffs = targetMech.health.hediffSet.hediffs;
                    foreach (Hediff h in allHediffs)
                    {
                        if (h.def.HasComp(typeof(ApocryphaLib.HediffComp_LPC)))
                        {
                            if (h is Hediff_Level lpcLevel)
                            {
                                totalLPCLevel += (int)lpcLevel.level;
                            }
                        }
                    }

                    if (totalLPCLevel >= deckLevel)
                    {
                        Messages.Message("Modification_NoAvailableSlots".Translate(targetMech.LabelShort, deckLevel, totalLPCLevel), targetMech, MessageTypeDefOf.RejectInput);

                        return false;
                    }
                }
            }

            return true;
        }
    }
}
