using HarmonyLib;
using System.Reflection;
using Verse;

namespace ApocryphaLib
{
    [StaticConstructorOnStartup]
    public static class HMC_HarmonyMain
    {
        public static readonly MethodInfo m_FinalizeAndAddInjury;

        static HMC_HarmonyMain()
        {
            var harmony = new Harmony("UN.ApocryphaLib");
            ReflectionCache.Initialize();

            m_FinalizeAndAddInjury = AccessTools.Method(
                typeof(DamageWorker_AddInjury),
                "FinalizeAndAddInjury",
                [
                    typeof(Pawn),
                    typeof(float),
                    typeof(DamageInfo),
                    typeof(DamageWorker.DamageResult)
                ]
            );

            if (m_FinalizeAndAddInjury == null)
            {
                Log.Error("[APL] Harmony patching failed: Could not find method 'FinalizeAndAddInjury' in type 'Verse.DamageWorker_AddInjury'.");
            }

            harmony.PatchAll();

            Log.Message("[APL] All patches loaded successfully.");
        }
    }
}