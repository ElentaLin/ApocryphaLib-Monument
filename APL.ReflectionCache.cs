using HarmonyLib;
using System.Reflection;
using Verse;

namespace ApocryphaLib
{
    public static class ReflectionCache
    {
        public static readonly FieldInfo Stance_Busy_focusTarg;

        public static readonly FieldInfo Verb_currentTarget;
        static ReflectionCache()
        {
            Stance_Busy_focusTarg = AccessTools.Field(typeof(Stance_Busy), "focusTarg");
            Verb_currentTarget = AccessTools.Field(typeof(Verb), "currentTarget");
        }
        public static void Initialize()
        {

        }
    }
}