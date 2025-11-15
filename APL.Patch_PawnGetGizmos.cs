using HarmonyLib;
using System.Collections.Generic;
using Verse;

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_Pawn_GetGizmos
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo originalGizmo in __result)
            {
                yield return originalGizmo;
            }

            ThingWithComps primaryWeapon = __instance.equipment?.Primary;
            if (primaryWeapon != null)
            {
                CompWeaponHeat heatComp = primaryWeapon.GetComp<CompWeaponHeat>();

                if (heatComp != null)
                {
                    foreach (Gizmo compGizmo in heatComp.CompGetGizmosExtra())
                    {
                        yield return compGizmo;
                    }
                }
            }
        }
    }
}