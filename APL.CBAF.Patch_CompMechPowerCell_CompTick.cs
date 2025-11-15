using HarmonyLib;
using RimWorld;
using Verse;

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(CompMechPowerCell), nameof(CompMechPowerCell.CompTick))]
    public static class Patch_CompMechPowerCell_CompTick
    {
        public static bool Prefix(CompMechPowerCell __instance)
        {
            Pawn dronePawn = __instance.parent as Pawn;
            if (dronePawn == null) return true; 

            CompMechPowerCell powerCell = __instance; 
            if (powerCell.Props.totalPowerTicks <= 0) return true; 
            float lowPowerThreshold = powerCell.Props.totalPowerTicks * 0.05f;

            if (powerCell.PowerTicksLeft > lowPowerThreshold)
            {
                return true; 
            }

            if (dronePawn == null || dronePawn.Dead || dronePawn.Destroyed || !dronePawn.Spawned || dronePawn.Downed || (powerCell != null && powerCell.PowerTicksLeft <= 0))
            {
                return true; 
            }

            ThingComp_DroneLink linkComp = dronePawn.GetComp<ThingComp_DroneLink>();
            if (linkComp != null && linkComp.mothership != null)
            {
                linkComp.InitiateRecall();
                return false;
            }

            return true;
        }
    }
}