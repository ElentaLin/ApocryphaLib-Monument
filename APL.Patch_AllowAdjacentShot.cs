using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ApocryphaLib
{
    public class CompProperties_FastDraw : CompProperties
    {
        public CompProperties_FastDraw()
        {
            compClass = typeof(FastDraw);
        }
    }
    public class FastDraw : ThingComp
    {

    }

    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(VerbUtility), "AllowAdjacentShot")]
    public static class VerbUtility_AllowAdjacentShot_Patch
    {
        public static void Postfix(ref bool __result, Thing caster)
        {
            if (__result)
            {
                return;
            }
            if (caster is Pawn pawn && pawn.equipment?.Primary != null)
            {
                if (pawn.equipment.Primary.GetComp<FastDraw>() != null)
                {
                    __result = true;
                }
            }
        }
    }

    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(JobGiver_ReactToCloseMeleeThreat), "TryGiveJob")]
    public static class JobGiver_ReactToCloseMeleeThreat_Patch
    {
        public static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (pawn.equipment?.Primary == null)
            {
                return true;
            }

            if (pawn.equipment.Primary.GetComp<FastDraw>() != null)
            {
                __result = null;
                return false;
            }
            return true;
        }
    }
}
