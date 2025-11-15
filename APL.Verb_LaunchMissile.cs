using Verse;
using RimWorld;

namespace ApocryphaLib
{
    public class Verb_LaunchMissile : Verb_CastAbility
    {
        public VerbProperties_LaunchMissile VerbProps => this.verbProps as VerbProperties_LaunchMissile;
        public override void DrawHighlight(LocalTargetInfo target)
        {
            base.DrawHighlight(target);

            if (target.IsValid && this.VerbProps.explosionRadius > 0f)
            {
                GenDraw.DrawRadiusRing(target.Cell, this.VerbProps.explosionRadius, this.VerbProps.explosionRadiusRingColor);
            }
        }
        protected override bool TryCastShot()
        {
            bool castSuccess = base.TryCastShot();
            if (!castSuccess) return false;

            var props = this.VerbProps;
            if (props?.missileDef == null)
            {
                Log.Error("Verb_LaunchMissile is missing missileDef in its properties.");
                return false;
            }

            if (!(SkyfallerMaker.MakeSkyfaller(props.missileDef) is Missile missile))
            {
                Log.Error($"Failed to create missile. Ensure {props.missileDef.defName} has thingClass ApocryphaLib.Missile");
                return false;
            }

            missile.Launch(this.caster, this.currentTarget, props);
            GenSpawn.Spawn(missile, this.currentTarget.Cell, this.caster.Map);

            return true;
        }
    }
}