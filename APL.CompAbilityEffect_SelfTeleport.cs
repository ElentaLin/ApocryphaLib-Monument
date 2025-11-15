using RimWorld;
using Verse;
using Verse.Sound;

namespace ApocryphaLib
{
    public class CompProperties_AbilitySelfTeleport : CompProperties_AbilityEffect
    {
        public IntRange stunTicks = new IntRange(0, 0);
        public EffecterDef entryEffect;
        public EffecterDef exitEffect;
        public SoundDef entrySound;
        public SoundDef exitSound;
        public CompProperties_AbilitySelfTeleport()
        {
            this.compClass = typeof(CompAbilityEffect_SelfTeleport);
        }
    }
    public class CompAbilityEffect_SelfTeleport : CompAbilityEffect
    {
        public new CompProperties_AbilitySelfTeleport Props
        {
            get { return (CompProperties_AbilitySelfTeleport)this.props; }
        }
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {

            Pawn caster = this.parent.pawn;

            if (this.Props.entrySound != null)
            {
                this.Props.entrySound.PlayOneShot(new TargetInfo(caster.Position, caster.Map));
            }
            if (this.Props.entryEffect != null)
            {
                this.parent.AddEffecterToMaintain(this.Props.entryEffect.Spawn(caster, caster.Map), caster.Position, 60);
            }

            caster.Position = target.Cell;

            if (this.Props.exitSound != null)
            {
                this.Props.exitSound.PlayOneShot(new TargetInfo(target.Cell, caster.Map));
            }
            if (this.Props.exitEffect != null)
            {
                this.parent.AddEffecterToMaintain(this.Props.exitEffect.Spawn(target.Cell, caster.Map), target.Cell, 60);
            }

            if ((caster.Faction == Faction.OfPlayer || caster.IsPlayerControlled) && caster.Position.Fogged(caster.Map))
            {
                FloodFillerFog.FloodUnfog(caster.Position, caster.Map);
            }

            int stunDuration = this.Props.stunTicks.RandomInRange;
            if (stunDuration > 0)
            {
                caster.stances.stunner.StunFor(stunDuration, this.parent.pawn, false, false);
            }

            caster.Notify_Teleported();

            if (this.Props.clamorType != null)
            {
                GenClamor.DoClamor(caster, target.Cell, this.Props.clamorRadius, this.Props.clamorType);
            }
        }
        public override bool Valid(LocalTargetInfo target, bool showMessages = true)
        {
            Pawn caster = this.parent.pawn;

            if (!target.IsValid)
            {
                return false; 
            }

            if (!target.Cell.InBounds(caster.Map))
            {
                return false;
            }

            if (!target.Cell.Standable(caster.Map))
            {
                if (showMessages)
                {
                    Messages.Message("CannotTeleportStand".Translate(), caster, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            if (target.Cell.Filled(caster.Map))
            {
                if (showMessages)
                {

                    Messages.Message("CannotTeleportFilled".Translate(), caster, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            return base.Valid(target, showMessages);
        }
    }
}