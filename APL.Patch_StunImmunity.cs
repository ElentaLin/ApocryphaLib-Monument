using HarmonyLib;
using RimWorld;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_StunImmunity : CompProperties
    {
        public CompProperties_StunImmunity()
        {
            compClass = typeof(CompStunImmunity);
        }
    }
    public class CompStunImmunity : ThingComp
    {

    }

    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(StunHandler), nameof(StunHandler.StunFor))]
    public static class Patch_StunHandler_StunFor_Immunity
    {
        public static bool Prefix(StunHandler __instance)
        {
            Thing parentThing = __instance.parent;

            if (parentThing != null && parentThing.TryGetComp<CompStunImmunity>() != null)
            {
                return false;
            }
            return true;
        }
    }
}