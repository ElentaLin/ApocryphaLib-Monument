using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ApocryphaLib
{
    public class HediffComp_DroneDeckLogic : HediffComp
    {
        private List<DroneSlot> droneSlots = new List<DroneSlot>();
        private Hediff_Level _parentHediff;
        private float currentAmount;
        public int maxToFill;
        public HediffCompProperties_DroneDeckLogic Props => (HediffCompProperties_DroneDeckLogic)this.props;
        public float CurrentResourceAmount => this.currentAmount;
        public float CurrentResourcePercent => this.currentAmount / this.Props.resourceCapacity;
        public int AmountToAutofill
        {
            get
            {
                if (this.Props.resourceDef == null) return 0;

                int needed = Mathf.RoundToInt(this.maxToFill - this.currentAmount);
                return Mathf.Max(needed, 0); 
            }
        }
        public void AddResource(float amount)
        {
            this.currentAmount = Mathf.Clamp(this.currentAmount + amount, 0, this.Props.resourceCapacity);
        }
        public bool autoDeployEnabled = false;
        public bool allowResupply = true; 
        public override void CompPostMake()
        {
            base.CompPostMake();
            this.maxToFill = Mathf.RoundToInt(this.Props.resourceCapacity);
        }
        public Hediff_Level ParentHediff
        {
            get
            {
                if (_parentHediff == null)
                {
                    _parentHediff = this.parent as Hediff_Level;
                    if (_parentHediff == null)
                    {
                        Log.Error("[APL] HediffComp_DroneDeckLogic failed");
                    }
                }
                return _parentHediff;
            }
        }
        public int TotalSlots => ParentHediff?.level ?? 0;
        public List<DroneSlot> AllSlots => this.droneSlots;
        public override void CompPostTickInterval(ref float severityAdjustment, int delta)
        {
            base.CompPostTickInterval(ref severityAdjustment, delta); 
            ReconcileSlots();
            TickSlots(delta);

            if (autoDeployEnabled && this.parent.pawn.IsHashIntervalTick(60))
            {
                if (this.parent.pawn.Spawned && !this.parent.pawn.Downed && !this.parent.pawn.InMentalState)
                {
                    TryAutoDeploy();
                }
            }
        }
        private void ReconcileSlots()
        {
            int maxSlots = this.TotalSlots;
            var sortedLpcHediffs = this.parent.pawn.health.hediffSet.hediffs
                .Where(h => h.TryGetComp<HediffComp_LPC>() != null) 
                .OrderBy(h => h.tickAdded)
                .ToList();

            List<DroneSlot> newSlotList = new List<DroneSlot>();
            int slotsCreatedSoFar = 0;

            foreach (Hediff lpcHediff in sortedLpcHediffs)
            {
                if (slotsCreatedSoFar >= maxSlots) break;
                int squadLevel = (lpcHediff as Hediff_Level)?.level ?? 1;
                for (int i = 0; i < squadLevel; i++)
                {
                    if (slotsCreatedSoFar >= maxSlots) break;
                    DroneSlot existingSlot = this.droneSlots.FirstOrDefault(
                        s => s.sourceLPCHediff == lpcHediff && !newSlotList.Contains(s)
                    );
                    if (existingSlot != null) newSlotList.Add(existingSlot);
                    else newSlotList.Add(new DroneSlot(lpcHediff));
                    slotsCreatedSoFar++;
                }
            }
            var removedSlots = this.droneSlots.Except(newSlotList).ToList();
            foreach (var removedSlot in removedSlots)
            {
                if (removedSlot.deployedPawn != null && !removedSlot.deployedPawn.Destroyed)
                {
                    removedSlot.deployedPawn.Kill(null, null);
                }
            }
            this.droneSlots = newSlotList;
        }
        private void TickSlots(int delta)
        {
            Need energyNeed = this.parent.pawn.needs?.energy;

            foreach (DroneSlot slot in this.droneSlots)
            {
                if (slot.currentState == DroneSlotState.Manufacturing)
                {
                    HediffCompProperties_LPC lpcProps = slot.SourceLPCComp?.Props;
                    if (lpcProps == null)
                    {
                        slot.currentState = DroneSlotState.Destroyed;
                        continue;
                    }
                    float drainPerTick = lpcProps.manufacturingEnergyCostPerTick;
                    float drainForInterval = drainPerTick * delta;
                    if (energyNeed == null || energyNeed.CurLevel < drainForInterval)
                    {

                        slot.currentState = DroneSlotState.Destroyed; 
                        slot.progressTicks = 0; 

                        Messages.Message(
                            "DroneManufacturingFailed_PowerLoss".Translate(
                                lpcProps.dronePawnKind.label,
                                this.parent.pawn.LabelShortCap
                            ),
                            this.parent.pawn,
                            MessageTypeDefOf.NegativeEvent
                        );
                        continue; 
                    }

                    energyNeed.CurLevel -= drainForInterval;
                    slot.progressTicks -= delta;

                    if (slot.progressTicks <= 0)
                    {
                        slot.currentState = DroneSlotState.Stocked_Ready;
                    }
                }

                else if (slot.currentState == DroneSlotState.Stocked_Rearming)
                {
                    slot.progressTicks -= delta;
                    if (slot.progressTicks <= 0)
                    {
                        slot.currentState = DroneSlotState.Stocked_Ready;
                    }
                }
                else if (slot.currentState == DroneSlotState.Deployed)
                {
                    if (slot.deployedPawn == null || slot.deployedPawn.Destroyed || slot.deployedPawn.Dead)
                    {
                        slot.currentState = DroneSlotState.Destroyed;
                        slot.deployedPawn = null;
                    }
                }
            }
        }
        public override IEnumerable<Gizmo> CompGetGizmos() 
        {
            yield return new Gizmo_DeckStatus_Integrated(this);

            yield return GetDeployGizmo();

            yield return GetManufactureGizmo();

            yield return GetManualRecallGizmo();

            yield return GetEjectLPCGizmo();

            yield return GetAutoDeployGizmo();

            if (this.Props.resourceDef != null) 
            {
                yield return GetAllowResupplyGizmo();
            }
        }
        private Command_Action GetDeployGizmo()
        {
            Command_Action deployGizmo = new Command_Action();
            deployGizmo.defaultLabel = "DeckLogic_Deploy_Label".Translate();
            deployGizmo.defaultDesc = "DeckLogic_Deploy_Desc".Translate();
            deployGizmo.icon = ContentFinder<Texture2D>.Get("Icons/DeployGizmo");

            var readyGroups = this.droneSlots
                .Where(s => s.currentState == DroneSlotState.Stocked_Ready && s.SourceLPCComp != null)
                .GroupBy(s => s.SourceLPCComp.Props.dronePawnKind);

            if (!readyGroups.Any())
            {
                deployGizmo.Disable("DeckLogic_Deploy_DisableNoReady".Translate());
            }

            deployGizmo.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (var group in readyGroups)
                {
                    PawnKindDef droneKind = group.Key;
                    int count = group.Count();

                    options.Add(new FloatMenuOption(
                        "DeckLogic_Deploy_FloatOption".Translate(droneKind.label, count),
                        delegate
                        {
                            DroneSlot slotToDeploy = this.droneSlots.First(
                                s => s.SourceLPCComp != null &&
                                     s.SourceLPCComp.Props.dronePawnKind == droneKind &&
                                     s.currentState == DroneSlotState.Stocked_Ready
                            );
                            StartTargetedDeploy(slotToDeploy);
                        }
                    ));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            };
            return deployGizmo;
        }
        private Command_Action GetManufactureGizmo()
        {
            Command_Action manuGizmo = new Command_Action();
            manuGizmo.defaultLabel = "DeckLogic_Manufacture_Label".Translate();
            manuGizmo.defaultDesc = "DeckLogic_Manufacture_Desc".Translate();
            manuGizmo.icon = ContentFinder<Texture2D>.Get("Icons/ManufactureGizmo");

            var destroyedGroups = this.droneSlots
                .Where(s => s.currentState == DroneSlotState.Destroyed && s.SourceLPCComp != null)
                .GroupBy(s => s.SourceLPCComp.Props.dronePawnKind);

            if (!destroyedGroups.Any())
            {
                manuGizmo.Disable("DeckLogic_Manufacture_DisableNoDestroyed".Translate());
            }
            else
            {
                bool isBayOccupied = this.droneSlots.Any(s => s.currentState == DroneSlotState.Manufacturing);
                if (isBayOccupied)
                {
                    manuGizmo.Disable("DeckLogic_Manufacture_DisableBayOccupied".Translate());
                }
            }


            manuGizmo.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();

                Need energyNeed = this.parent.pawn.needs?.energy;

                foreach (var group in destroyedGroups)
                {
                    PawnKindDef droneKind = group.Key;
                    int count = group.Count();
                    HediffCompProperties_LPC lpcProps = group.First().SourceLPCComp.Props;
                    float totalEnergyCost = lpcProps.manufacturingEnergyCostPerTick * lpcProps.manufacturingTimeTicks;
                    float resourceCost = lpcProps.manufacturingResourceCost;

                    string label;
                    Action action = null;

                    if (energyNeed == null)
                    {
                        label = "DeckLogic_Manufacture_FloatOptionNoEnergyNeed".Translate(droneKind.label, count);
                    }
                    else
                    {
                        float totalCostPercent = totalEnergyCost / energyNeed.MaxLevel;
                        if (resourceCost > 0 && this.Props.resourceDef != null)
                        {
                            label = "DeckLogic_Manufacture_FloatOptionBoth".Translate(droneKind.label, count, totalCostPercent.ToStringPercent(), resourceCost, this.Props.resourceDef.label);
                        }
                        else
                        {
                            label = "DeckLogic_Manufacture_FloatOptionEnergy".Translate(droneKind.label, count, totalCostPercent.ToStringPercent());
                        }

                        action = delegate
                        {
                            Need currentEnergyNeed = this.parent.pawn.needs?.energy;
                            if (currentEnergyNeed == null) return; 
                            if (resourceCost > 0 && this.currentAmount < resourceCost)
                            {
                                Messages.Message(
                                    "Dronemanufacturingfailure_NoResource".Translate( 
                                        lpcProps.dronePawnKind.label, 
                                        this.parent.pawn.LabelShortCap, 
                                        resourceCost.ToString("F0"), 
                                        this.Props.resourceDef.label, 
                                        this.currentAmount.ToString("F0") 
                                    ),
                                    this.parent.pawn,
                                    MessageTypeDefOf.RejectInput
                                );
                                return; 
                            }

                            if (currentEnergyNeed.CurLevel < totalEnergyCost * 1.25f)
                            {
                                Messages.Message(
                                    "Dronemanufacturingfailure_relatedrisks".Translate(
                                        lpcProps.dronePawnKind.label,
                                        this.parent.pawn.LabelShortCap, 
                                        (totalEnergyCost / currentEnergyNeed.MaxLevel).ToStringPercent(), 
                                        currentEnergyNeed.CurLevelPercentage.ToStringPercent()
                                    ),
                                    this.parent.pawn,
                                    MessageTypeDefOf.RejectInput
                                );
                                return; 
                            }

                            if (resourceCost > 0)
                            {
                                this.currentAmount -= resourceCost;
                            }

                            DroneSlot slotToManu = this.droneSlots.First(
                                s => s.SourceLPCComp != null &&
                                     s.SourceLPCComp.Props.dronePawnKind == droneKind &&
                                     s.currentState == DroneSlotState.Destroyed 
                            );
                            TryManufactureDrone(slotToManu);
                        };
                    }

                    options.Add(new FloatMenuOption(label, action));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            };
            return manuGizmo;        
        }

        private Command_Action GetManualRecallGizmo()
        {
            Command_Action recallGizmo = new Command_Action();
            recallGizmo.defaultLabel = "DeckLogic_Recall_Label".Translate();
            recallGizmo.defaultDesc = "DeckLogic_Recall_Desc".Translate();
            recallGizmo.icon = ContentFinder<Texture2D>.Get("Icons/RecallGizmo");
            var deployedSlots = this.droneSlots
                .Where(s => s.currentState == DroneSlotState.Deployed && s.deployedPawn != null)
                .ToList();

            if (!deployedSlots.Any())
            {
                recallGizmo.Disable("DeckLogic_Recall_DisableNoDeployed".Translate());
            }

            recallGizmo.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();

                foreach (DroneSlot slot in deployedSlots)
                {
                    Pawn dronePawn = slot.deployedPawn; 
                    if (dronePawn == null) continue;

                    string label = "DeckLogic_Recall_FloatOptionOne".Translate(dronePawn.LabelShortCap);

                    Action recallOneAction = delegate
                    {
                        string failreason = null;
                        if (dronePawn == null || dronePawn.Destroyed) failreason = "DeckLogic_Recall_FailMissing".Translate();
                        else if (dronePawn.Dead) failreason = "DeckLogic_Recall_FailDead".Translate();
                        else if (!dronePawn.Spawned) failreason = "DeckLogic_Recall_FailOffMap".Translate();
                        else if (dronePawn.Downed) failreason = "DeckLogic_Recall_FailDowned".Translate();

                        if (failreason != null)
                        {
                            Messages.Message(
                                "CannotRecallPawn".Translate( 
                                    dronePawn.LabelShortCap, 
                                    failreason 
                                ),
                                dronePawn,
                                MessageTypeDefOf.RejectInput 
                            );
                            return; 
                        }

                        if (dronePawn == null || dronePawn.Destroyed) return;
                        dronePawn.GetComp<ThingComp_DroneLink>()?.InitiateRecall();
                    };
                    options.Add(new FloatMenuOption(label, recallOneAction));
                }

                if (deployedSlots.Count > 1)
                {

                    string recallAllLabel = "DeckLogic_Recall_FloatOptionAll".Translate();
                    Action recallAllAction = delegate
                    {
                        var dronesToRecall = this.droneSlots
                            .Where(s => s.currentState == DroneSlotState.Deployed && s.deployedPawn != null)
                            .Select(s => s.deployedPawn)
                            .ToList();

                        if (!dronesToRecall.Any()) return;
                        foreach (Pawn p in dronesToRecall)
                        {
                            p.GetComp<ThingComp_DroneLink>()?.InitiateRecall();
                        }
                    };
                    options.Add(new FloatMenuOption(recallAllLabel, recallAllAction));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            };
            return recallGizmo;
        }
        private Command_Action GetEjectLPCGizmo()
        {
            Command_Action ejectGizmo = new Command_Action();
            ejectGizmo.defaultLabel = "DeckLogic_Eject_Label".Translate();
            ejectGizmo.defaultDesc = "DeckLogic_Eject_Desc".Translate();
            ejectGizmo.icon = ContentFinder<Texture2D>.Get("Icons/EjectGizmo"); 
            var lpcHediffs = this.parent.pawn.health.hediffSet.hediffs
                .Where(h => h.def.HasComp(typeof(HediffComp_LPC)))
                .OfType<Hediff_Level>() 
                .ToList();

            if (!lpcHediffs.Any())
            {
                ejectGizmo.Disable("DeckLogic_Eject_DisableNoLPCs".Translate());
            }

            ejectGizmo.action = delegate
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();

                foreach (Hediff_Level lpcLevel in lpcHediffs)
                {
                    ThingDef itemToSpawnDef = lpcLevel.def.spawnThingOnRemoved;
                    if (itemToSpawnDef == null) continue;

                    string label = "DeckLogic_Eject_FloatOptionOne".Translate(lpcLevel.LabelBase, lpcLevel.level);

                    Action reduceLevelAction = delegate
                    {
                        if (lpcLevel == null || lpcLevel.level <= 0 || !this.parent.pawn.health.hediffSet.hediffs.Contains(lpcLevel))
                        {
                            return; 
                        }

                        lpcLevel.ChangeLevel(-1); 
                        SpawnLPCItem(itemToSpawnDef, 1); 
                    };

                    options.Add(new FloatMenuOption(label, reduceLevelAction));
                }

                string ejectAllLabel = "DeckLogic_Eject_FloatOptionAll".Translate();
                Action ejectAllAction = delegate
                {
                    var lpcsToEject = this.parent.pawn.health.hediffSet.hediffs
                        .Where(h => h.def.HasComp(typeof(HediffComp_LPC)))
                        .OfType<Hediff_Level>()
                        .ToList();

                    if (!lpcsToEject.Any())
                    {
                        return; 
                    }

                    Dictionary<ThingDef, int> itemsToSpawn = new Dictionary<ThingDef, int>();
                    foreach (Hediff_Level h in lpcsToEject)
                    {
                        if (h.def.spawnThingOnRemoved != null)
                        {
                            int level = (int)h.level;
                            ThingDef itemDef = h.def.spawnThingOnRemoved;
                            if (itemsToSpawn.ContainsKey(itemDef))
                            {
                                itemsToSpawn[itemDef] += level;
                            }
                            else
                            {
                                itemsToSpawn[itemDef] = level;
                            }
                        }
                        this.parent.pawn.health.RemoveHediff(h);
                    }

                    foreach (var pair in itemsToSpawn)
                    {
                        SpawnLPCItem(pair.Key, pair.Value);
                    }
                };

                if (lpcHediffs.Any())
                {
                    options.Add(new FloatMenuOption(ejectAllLabel, ejectAllAction));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            };

            return ejectGizmo;
        }

        private Command_Toggle GetAllowResupplyGizmo()
        {
            Command_Toggle resupplyGizmo = new Command_Toggle();
            resupplyGizmo.defaultLabel = "DeckLogic_Resupply_Label".Translate();
            resupplyGizmo.defaultDesc = "DeckLogic_Resupply_Desc".Translate();
            resupplyGizmo.icon = ContentFinder<Texture2D>.Get("Icons/AllowResupplyGizmo"); 
            resupplyGizmo.isActive = () => this.allowResupply;
            resupplyGizmo.toggleAction = () => { this.allowResupply = !this.allowResupply; };
            return resupplyGizmo;
        }

        private void SpawnLPCItem(ThingDef itemDef, int count)
        {
            if (itemDef == null || count <= 0) return;

            Thing thing = ThingMaker.MakeThing(itemDef);
            thing.stackCount = count;
            GenPlace.TryPlaceThing(
                thing,
                this.parent.pawn.Position,
                this.parent.pawn.Map,
                ThingPlaceMode.Near
            );
        }
        private Command_Toggle GetAutoDeployGizmo()
        {
            Command_Toggle autoDeployGizmo = new Command_Toggle();
            autoDeployGizmo.defaultLabel = "DeckLogic_AutoDeploy_Label".Translate();
            autoDeployGizmo.defaultDesc = "DeckLogic_AutoDeploy_Desc".Translate();
            autoDeployGizmo.icon = ContentFinder<Texture2D>.Get("Icons/AutoDeployGizmo");
            autoDeployGizmo.isActive = () => this.autoDeployEnabled;
            autoDeployGizmo.toggleAction = () => { this.autoDeployEnabled = !this.autoDeployEnabled; };

            if (!this.droneSlots.Any(s => s.SourceLPCComp != null))
            {
                autoDeployGizmo.Disable("DeckLogic_AutoDeploy_DisableNoLPCs".Translate());
            }
            return autoDeployGizmo;
        }
        private void TryAutoDeploy()
        {
            DroneSlot slot = this.droneSlots.FirstOrDefault(s => s.currentState == DroneSlotState.Stocked_Ready);
            if (slot == null)
            {
                return; 
            }

            if (TryFindRandomValidDeployCell(out IntVec3 deployCell))
            {
                TryDeployDroneAt(slot, deployCell);
            }
        }
        private bool TryFindRandomValidDeployCell(out IntVec3 cell)
        {
            Pawn pawn = this.parent.pawn;

            return GenRadial.RadialCellsAround(pawn.Position, 4.9f, true) 
                .Where(c => CanDeployAt(c, pawn.Map, out _)) 
                .TryRandomElement(out cell);
        }
        public void StartTargetedDeploy(DroneSlot slot)
        {
            float deployRange = 9.9f;
            TargetingParameters tp = new TargetingParameters
            {
                canTargetLocations = true,
                validator = (TargetInfo t) =>
                    t.Cell.DistanceTo(this.parent.pawn.Position) <= deployRange &&
                    CanDeployAt(t.Cell, this.parent.pawn.Map, out _) 
            };

            Find.Targeter.BeginTargeting(
                tp,
                (LocalTargetInfo target) => { TryDeployDroneAt(slot, target.Cell); },
                
                (LocalTargetInfo target) =>
                {
                    if (CanDeployAt(target.Cell, this.parent.pawn.Map, out _))
                    {
                        GenDraw.DrawTargetHighlight(target);
                    }
                }
            );
        }
        private bool CanDeployAt(IntVec3 cell, Map map, out string reason)
        {
            if (!cell.InBounds(map))
            {
                reason = "DeckLogic_DeployFail_Bounds".Translate();
                return false;
            }
            if (cell.Fogged(map))
            {
                reason = "DeckLogic_DeployFail_Fogged".Translate();
                return false;
            }
            if (cell.Filled(map) || cell.GetEdifice(map) != null)
            {
                reason = "AbilityOccupiedCells".Translate(); 
                return false;
            }

            reason = null;
            return true;
        }
        private void TryDeployDroneAt(DroneSlot slot, IntVec3 cell)
        {
            if (slot.currentState != DroneSlotState.Stocked_Ready)
            {
                return;
            }

            Map map = this.parent.pawn.Map;

            if (!CanDeployAt(cell, map, out string reason))
            {
                bool foundValidCell = false;
                foreach (IntVec3 adjCell in GenAdjFast.AdjacentCells8Way(cell)) 
                {
                    if (CanDeployAt(adjCell, map, out _))
                    {
                        cell = adjCell;
                        foundValidCell = true;
                        break;
                    }
                }

                if (!foundValidCell)
                {
                    Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false); 
                    return;
                }
            }

            Pawn pawnToSpawn = PawnGenerator.GeneratePawn(slot.SourceLPCComp.Props.dronePawnKind, this.parent.pawn.Faction);
            pawnToSpawn.SetFaction(this.parent.pawn.Faction);
            GenSpawn.Spawn(pawnToSpawn, cell, map, Rot4.Random);
            FleckMaker.Static(cell, map, FleckDefOf.PsycastSkipInnerExit);
            FleckMaker.Static(cell, map, FleckDefOf.PsycastSkipOuterRingExit);
            SoundDefOf.Psycast_Skip_Exit.PlayOneShot(new TargetInfo(cell, map));
            slot.currentState = DroneSlotState.Deployed;
            slot.deployedPawn = pawnToSpawn;
            pawnToSpawn.GetComp<ThingComp_DroneLink>().mothership = this.parent.pawn;
        }
        private void TryManufactureDrone(DroneSlot slot)
        {
            slot.currentState = DroneSlotState.Manufacturing;
            slot.progressTicks = slot.SourceLPCComp.Props.manufacturingTimeTicks;
        }
        public void Notify_DroneRecalled(Pawn drone)
        {
            DroneSlot slot = this.droneSlots.FirstOrDefault(s => s.deployedPawn == drone);
            if (slot != null)
            {
                slot.currentState = DroneSlotState.Stocked_Rearming;
                slot.progressTicks = slot.SourceLPCComp.Props.rearmTimeTicks;
                slot.deployedPawn = null;
            }
        }
        public override void CompExposeData()
        {
            base.CompExposeData(); 
            Scribe_Collections.Look(ref this.droneSlots, "droneSlots", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (droneSlots == null) droneSlots = new List<DroneSlot>();
                droneSlots.RemoveAll(
                    s => s.deployedPawn != null && (s.deployedPawn.Destroyed || s.deployedPawn.Dead)
                );
                Scribe_Values.Look(ref this.currentAmount, "currentAmount", 0f);
                Scribe_Values.Look(ref this.maxToFill, "maxToFill", Mathf.RoundToInt(this.Props.resourceCapacity));
                Scribe_Values.Look(ref this.autoDeployEnabled, "autoDeployEnabled", false);
                Scribe_Values.Look(ref this.allowResupply, "allowResupply", true); 

                droneSlots.RemoveAll(
                    s => s.sourceLPCHediff == null ||
                         !this.parent.pawn.health.hediffSet.hediffs.Contains(s.sourceLPCHediff)
                );
            }
        }
    }
}