using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    public class CompProperties_WeaponHeat : CompProperties
    {
        public float maxHeat = 1500f;
        public float heatPerEnergy = 1f;
        public float dissipationRate = 1f;
        public int overheatDurationTicks = 1200;
        public float heatToResetTo = 0f;
        public float dissipationMultiplier = 2f;
        public Color barColorNormal = new(0f, 0.482353f, 0.839f, 0.654902f);
        public Color barColorWarning = new(0.976471f, 0.556863f, 0.113725f, 1f);
        public Color barColorDanger = new(0.831373f, 0f, 0f, 1f);
        public Color barColorOverheated = new(0.576471f, 0.584314f, 0.592157f, 1f);
        public Color barColorVenting = new(0.576471f, 0.584314f, 0.592157f, 1f);
        public bool addonDamageWhenOverheated = false;
        public DamageDef addonDamageDef;
        public float addonDamageAmount = 0f;
        public float addonDamageArmorPenetration = 0f;
        public CompProperties_WeaponHeat()
        {
            this.compClass = typeof(CompWeaponHeat);
        }
    }
    public enum HeatState
    {
        Cooling, 
        Overheated, 
        ForcedDissipating 
    }
    public class CompWeaponHeat : ThingComp
    {
        public float currentHeat;
        public HeatState state = HeatState.Cooling;
        private int overheatTicksLeft = 0;
        public float heatOnVentStart = 0f;
        public CompProperties_WeaponHeat Props => (CompProperties_WeaponHeat)this.props;
        public bool IsOverheated => this.state == HeatState.Overheated;
        public float HeatPercent => this.Props.maxHeat > 0 ? this.currentHeat / this.Props.maxHeat : 0f;
        public int OverheatTicksLeft => this.overheatTicksLeft;
        public float VentProgress => (this.heatOnVentStart > 0.01f) ? ((this.currentHeat / this.heatOnVentStart)) : 1f;
        public bool IsOperable => this.state == HeatState.Cooling;
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref this.currentHeat, "currentHeat", 0f);
            Scribe_Values.Look(ref this.state, "heatState", HeatState.Cooling);
            Scribe_Values.Look(ref this.overheatTicksLeft, "overheatTicksLeft", 0);
            Scribe_Values.Look(ref this.heatOnVentStart, "heatOnVentStart", 0f);
        }

        public override void CompTick()
        {
            base.CompTick();

            Pawn owner = (this.parent.ParentHolder as Pawn_EquipmentTracker)?.pawn;

            float actualDissipationRate = this.Props.dissipationRate;

            if (SafetyOverridesUtility.IsActive(owner))
            {
                actualDissipationRate *= 2f; 
            }

            switch (this.state)
            {
                case HeatState.Cooling:
                    if (this.currentHeat > 0)
                    {
                        this.currentHeat -= actualDissipationRate; 
                        if (this.currentHeat < 0) this.currentHeat = 0;
                    }
                    break;
                case HeatState.Overheated:
                    this.overheatTicksLeft--;
                    if (this.overheatTicksLeft <= 0)
                    {
                        this.currentHeat = this.Props.heatToResetTo;
                        this.state = HeatState.Cooling;
                    }
                    break;
                case HeatState.ForcedDissipating:
                    this.currentHeat -= actualDissipationRate * this.Props.dissipationMultiplier;
                    if (this.currentHeat <= 0)
                    {
                        this.currentHeat = 0;
                        this.state = HeatState.Cooling;
                    }
                    break;
            }
        }
        public void AddHeat(float energyConsumed)
        {
            if (this.state == HeatState.Overheated) return;

            this.currentHeat += energyConsumed * this.Props.heatPerEnergy;

            if (this.currentHeat >= this.Props.maxHeat)
            {
                TriggerOverheat();
            }
        }
        private void TriggerOverheat()
        {
            this.state = HeatState.Overheated;
            this.overheatTicksLeft = this.Props.overheatDurationTicks;
        }
        public void StartForcedDissipation()
        {
            if (IsOperable && this.currentHeat > 0)
            {
                this.state = HeatState.ForcedDissipating;
                this.heatOnVentStart = this.currentHeat;
            }
        }
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            yield return new Gizmo_HeatBar { heatComp = this };

            Pawn owner = (this.parent.ParentHolder as Pawn_EquipmentTracker)?.pawn;

            if (owner == null || !owner.IsPlayerControlled)
            {
                yield break;
            }

            Command_Action ventCommand = new Command_Action
            {
                defaultLabel = "VentCommand_Label".Translate(),
                defaultDesc = "VentCommand_Desc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Commands/Vent", true),
                action = this.StartForcedDissipation
            };

            if (SafetyOverridesUtility.IsActive(owner))
            {
                ventCommand.Disable("VentCommand_SafetyOverride".Translate());
            }
            else if (this.currentHeat <= 0.01f)
            {
                ventCommand.Disable("VentCommand_NoHeat".Translate());
            }
            else if (!IsOperable)
            {
                string reason;
                switch (this.state)
                {
                    case HeatState.Overheated:
                        reason = "VentCommand_Overheated".Translate();
                        break;
                    case HeatState.ForcedDissipating:
                        reason = "VentCommand_Venting".Translate();
                        break;
                    default:
                        reason = "VentCommand_Inoperable".Translate();
                        break;
                }
                ventCommand.Disable(reason);
            }

            yield return ventCommand;
        }
    }
}