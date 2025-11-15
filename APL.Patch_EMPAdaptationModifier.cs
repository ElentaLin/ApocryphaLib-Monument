using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;
using UnityEngine;

namespace ApocryphaLib
{
    public class EMPAdaptationModifierExtension : DefModExtension
    {
        public float adaptationTimeMultiplier = 1f;
    }

    [HarmonyPatch(typeof(StunHandler), nameof(StunHandler.Notify_DamageApplied))]
    public static class Patch_StunHandler_NotifyDamageApplied_AdaptationTime
    {
        [HarmonyTranspiler]
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            FieldInfo targetField = AccessTools.Field(typeof(DamageDef), nameof(DamageDef.stunAdaptationTicks));
            MethodInfo helperMethod = AccessTools.Method(typeof(Patch_StunHandler_NotifyDamageApplied_AdaptationTime), nameof(GetModifiedAdaptationTicks));
            var codes = new List<CodeInstruction>(instructions);

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].LoadsField(targetField))
                {
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0)); 
                    codes.Insert(i + 2, new CodeInstruction(OpCodes.Call, helperMethod));
                    break;
                }
            }
            return codes;
        }
        public static int GetModifiedAdaptationTicks(int originalTicks, StunHandler stunHandler)
        {
            Pawn pawn = stunHandler.parent as Pawn;
            if (pawn == null || pawn.health == null)
            {
                return originalTicks;
            }

            float finalMultiplier = 1f;

            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                var extension = hediff.def.GetModExtension<EMPAdaptationModifierExtension>();
                if (extension != null)
                {
                    finalMultiplier = extension.adaptationTimeMultiplier;
                    break; 
                }
            }

            int modified = (int)(originalTicks * finalMultiplier);
            return Mathf.Max(1, modified);
        }
    }
}