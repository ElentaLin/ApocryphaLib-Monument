using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_ImmuneToWeatherRangeLimit : CompProperties
    {
        public CompProperties_ImmuneToWeatherRangeLimit()
        {
            compClass = typeof(CompImmuneToWeatherRangeLimit);
        }
    }
    public class CompImmuneToWeatherRangeLimit : ThingComp { }

    [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.AdjustedRange))]
    public static class Patch_VerbProperties_AdjustedRange_WeatherImmunity
    {
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo targetMethod = AccessTools.Method(typeof(Mathf), nameof(Mathf.Min), [typeof(float), typeof(float)]);

            MethodInfo helperMethod = AccessTools.Method(typeof(Patch_VerbProperties_AdjustedRange_WeatherImmunity), nameof(ConditionalRangeCap));

            foreach (var instruction in instructions)
            {
                if (instruction.Calls(targetMethod))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_1);

                    yield return new CodeInstruction(OpCodes.Call, helperMethod);
                }
                else
                {
                    yield return instruction;
                }
            }
        }
        public static float ConditionalRangeCap(float currentRange, float weatherCap, Verb ownerVerb)
        {
            if (ownerVerb?.EquipmentSource?.GetComp<CompImmuneToWeatherRangeLimit>() != null)
            {
                return currentRange;
            }
            return Mathf.Min(currentRange, weatherCap);
        }
    }
}
