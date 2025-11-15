using HarmonyLib;
using UnityEngine;
using Verse;
using System.Reflection; 

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt))]
    public static class Patch_PawnRenderer_RenderPawnAt
    {
        private static FieldInfo pawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

        public static void Postfix(PawnRenderer __instance)
        {
            Pawn pawn = pawnField.GetValue(__instance) as Pawn;
            if (pawn == null || !pawn.Spawned)
            {
                return;
            }

            var deckLogic = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("APL_DroneDeck"))?.TryGetComp<HediffComp_DroneDeckLogic>();

            if (deckLogic == null)
            {
                return;
            }

            if (Find.Selector.IsSelected(pawn))
            {
                GenDraw.DrawRadiusRing(
                    pawn.Position,
                    9.9f, 
                    Color.white
                );
            }

            if (deckLogic.autoDeployEnabled)
            {
                GenDraw.DrawRadiusRing(
                    pawn.Position,
                    4.9f,
                    Color.cyan 
                );
            }
        }
    }
}