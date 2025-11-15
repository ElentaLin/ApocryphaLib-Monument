using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    [HarmonyPatch(typeof(Pawn_StanceTracker), "StanceTrackerTick")]
    public static class Patch_CheckAndRetargetWhileAiming
    {
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo methodToInject = AccessTools.Method(typeof(Patch_CheckAndRetargetWhileAiming), nameof(CheckAndRetargetWhileAiming));

            List<CodeInstruction> instructionList = instructions.ToList();

            List<CodeInstruction> injection = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, methodToInject)
            };

            instructionList.InsertRange(0, injection);

            return instructionList.AsEnumerable();
        }
        public static void CheckAndRetargetWhileAiming(Pawn_StanceTracker stanceTracker)
        {
            if (!(stanceTracker.curStance is Stance_Warmup stance_Warmup)) return;

            Verb verb = stance_Warmup.verb;

            if (verb == null || !(verb is IVerb))
            {
                return;
            }

            LocalTargetInfo currentTarget = verb.CurrentTarget;
            bool needsRetarget = currentTarget.HasThing &&
                                 (currentTarget.Thing.Destroyed || (currentTarget.Pawn != null && currentTarget.Pawn.DeadOrDowned));

            if (!needsRetarget) return;

            Pawn caster = verb.CasterPawn;
            if (caster == null || (!caster.Drafted && caster.mindState?.enemyTarget == null && (caster.CurJob == null || caster.CurJob.def != JobDefOf.AttackStatic)))
            {
                return;
            }

            VerbProperties_HMC hmcProps = verb.verbProps as VerbProperties_HMC;
            if (hmcProps == null)
            {
                return;
            }

            float range = verb.EffectiveRange;
            float maxAngleDeviation = hmcProps.aimingConeScanAngle; 
            Vector3 firingOrigin = caster.DrawPos;
            Vector3 lockedOnDirection = (currentTarget.CenterVector3 - firingOrigin).Yto0().normalized;

            Pawn newTarget = caster.Map.mapPawns.AllPawnsSpawned
                .Where(p =>
                    p != null && p != caster && p != currentTarget.Thing && 
                    !p.DeadOrDowned &&
                    p.HostileTo(caster.Faction) &&
                    p.Position.DistanceTo(caster.Position) <= range &&
                    verb.CanHitTarget(p) &&
                    Vector3.Angle((p.DrawPos - firingOrigin).Yto0().normalized, lockedOnDirection) <= maxAngleDeviation
                )
                .OrderBy(p => Vector3.Angle((p.DrawPos - firingOrigin).Yto0().normalized, lockedOnDirection))
                .FirstOrDefault();

            if (newTarget != null)
            {
                if (ReflectionCache.Stance_Busy_focusTarg == null || ReflectionCache.Verb_currentTarget == null) return;
                LocalTargetInfo newTargetInfo = new LocalTargetInfo(newTarget);
                ReflectionCache.Stance_Busy_focusTarg.SetValue(stance_Warmup, newTargetInfo);
                ReflectionCache.Verb_currentTarget.SetValue(verb, newTargetInfo);
            }
        }
    }
}