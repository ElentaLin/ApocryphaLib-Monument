using RimWorld;
using UnityEngine;
using Verse;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ApocryphaLib
{
    [StaticConstructorOnStartup]
    public class Gizmo_DeckStatus_Integrated : Gizmo
    {
        private HediffComp_DroneDeckLogic _deckComp;
        private static readonly Color EmptyBlockColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        private static readonly Color DestroyedBlockColor = ColorLibrary.Red;
        private static readonly Color ManufacturingBlockColor = Color.gray;
        private static readonly Color RearmingBlockColor = ColorLibrary.Yellow;
        private static readonly Color ReadyBlockColor = Color.green;
        private static readonly Color DeployedBlockColor = ColorLibrary.Orange;
        private static readonly Texture2D BarTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.34f, 0.42f, 0.43f));
        private static readonly Texture2D BarHighlightTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.43f, 0.54f, 0.55f));
        private static readonly Texture2D EmptyBarTex_Fuel = SolidColorMaterials.NewSolidColorTexture(new Color(0.03f, 0.035f, 0.05f));
        private static readonly Texture2D DragBarTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.74f, 0.97f, 0.8f));
        private static bool draggingBar;
        private float lastTargetValue;
        private float targetValue;
        private static List<float> bandPercentages;
        private const float Width = 320f;
        private const int MaxDisplaySlots = 16;
        private const float BoxSize = 14f;
        private const float BoxSpacing = 2f;
        public Gizmo_DeckStatus_Integrated(HediffComp_DroneDeckLogic comp)
        {
            this._deckComp = comp;
            this.Order = -110;
            targetValue = (float)_deckComp.maxToFill / _deckComp.Props.resourceCapacity;
            if (bandPercentages == null)
            {
                bandPercentages = new List<float>();
                int num = 12;
                for (int i = 0; i <= num; i++)
                {
                    float item = 1f / (float)num * (float)i;
                    bandPercentages.Add(item);
                }
            }
        }
        public override float GetWidth(float maxWidth)
        {
            return Width;
        }
        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            Rect rect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), 75f);
            Rect rectInner = rect.ContractedBy(6f);
            Widgets.DrawWindowBackground(rect);
            Rect topRect = new Rect(rectInner.x, rectInner.y, rectInner.width, 30f);
            Rect bottomRect = new Rect(rectInner.x, topRect.yMax + 4f, rectInner.width, 30f);
            DrawSlotsArea(topRect);
            DrawResourceArea(bottomRect);
            TooltipHandler.TipRegion(rect, () => BuildSlotTooltipString(), Gen.HashCombineInt(_deckComp.GetHashCode(), 34242368));
            return new GizmoResult(GizmoState.Clear);
        }
        private void DrawSlotsArea(Rect rect)
        {
            int totalSlots = _deckComp.TotalSlots;
            int activeSlots = _deckComp.AllSlots.Count;
            string label = "GizmoDeck_DeckLabel".Translate(activeSlots, totalSlots);

            Rect titleRect = rect.LeftPartPixels(Text.CalcSize(label).x + 5f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(titleRect, label);
            Text.Anchor = TextAnchor.UpperLeft;

            Rect slotsAreaRect = rect;
            slotsAreaRect.xMin = titleRect.xMax;
            float startX = slotsAreaRect.x + 20f;
            float startY = slotsAreaRect.y + (slotsAreaRect.height - BoxSize) / 2f;
            for (int i = 0; i < MaxDisplaySlots; i++)
            {
                Rect blockRect = new Rect(startX + (i * (BoxSize + BoxSpacing)), startY, BoxSize, BoxSize);

                if (i < activeSlots)
                {
                    DroneSlot slot = _deckComp.AllSlots[i];
                    Color color = GetColorForState(slot.currentState);
                    Widgets.DrawBoxSolid(blockRect, color);
                }
                else
                {
                    Color oldColor = GUI.color;
                    GUI.color = EmptyBlockColor;
                    Widgets.DrawBox(blockRect, 1, null);
                    GUI.color = oldColor;
                }
            }
        }
        private void DrawResourceArea(Rect rect)
        {
            TaggedString labelCap = _deckComp.Props.resourceDef?.LabelCap ?? "GizmoDeck_ResourceDefault".Translate();

            float labelWidth = Text.CalcSize(labelCap).x;
            Rect labelRect = rect.LeftPartPixels(labelWidth);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, labelCap);
            Text.Anchor = TextAnchor.UpperLeft;

            Rect barRect = rect;
            barRect.xMin = labelRect.xMax + 20f;
            lastTargetValue = targetValue;
            Widgets.DraggableBar(barRect, BarTex, BarHighlightTex, EmptyBarTex_Fuel, DragBarTex, ref draggingBar, _deckComp.CurrentResourcePercent, ref targetValue, bandPercentages, 24);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(barRect, $"{_deckComp.CurrentResourceAmount:F0} / {_deckComp.Props.resourceCapacity:F0}");
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(barRect, () => GetResourceBarTip(), Gen.HashCombineInt(_deckComp.GetHashCode(), 34242369));

            if (lastTargetValue != targetValue)
            {
                _deckComp.maxToFill = Mathf.RoundToInt(targetValue * _deckComp.Props.resourceCapacity);
            }
        }
        private Color GetColorForState(DroneSlotState state)
        {
            switch (state)
            {
                case DroneSlotState.Destroyed: return DestroyedBlockColor;
                case DroneSlotState.Manufacturing: return ManufacturingBlockColor;
                case DroneSlotState.Stocked_Rearming: return RearmingBlockColor;
                case DroneSlotState.Stocked_Ready: return ReadyBlockColor;
                case DroneSlotState.Deployed: return DeployedBlockColor;
                default: return EmptyBlockColor;
            }
        }
        private string GetResourceBarTip()
        {
            StringBuilder stringBuilder = new StringBuilder();
            string resourceLabel = _deckComp.Props.resourceDef?.label ?? "GizmoDeck_ResourceDefault".Translate();
            stringBuilder.AppendLine("GizmoDeck_AutofillTip".Translate(resourceLabel, _deckComp.maxToFill.ToString()));
            stringBuilder.AppendLine();
            stringBuilder.AppendInNewLine("GizmoDeck_AutofillDesc".Translate());
            return stringBuilder.ToString();
        }
        private string BuildSlotTooltipString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("GizmoDeck_TooltipTitle".Translate().Colorize(ColoredText.TipSectionTitleColor));
            sb.AppendLine("GizmoDeck_TooltipSlots".Translate(_deckComp.AllSlots.Count, _deckComp.TotalSlots) + "\n");

            var groups = _deckComp.AllSlots
                .Where(s => s.SourceLPCComp != null)
                .GroupBy(s => s.SourceLPCComp.Props.dronePawnKind);

            if (!groups.Any())
            {
                sb.AppendLine("GizmoDeck_TooltipNoLPC".Translate());
            }
            foreach (var group in groups)
            {
                PawnKindDef kind = group.Key;
                int total = group.Count();

                int ready = group.Count(s => s.currentState == DroneSlotState.Stocked_Ready);
                int deployed = group.Count(s => s.currentState == DroneSlotState.Deployed);
                int manufacturing = group.Count(s => s.currentState == DroneSlotState.Manufacturing);
                int rearming = group.Count(s => s.currentState == DroneSlotState.Stocked_Rearming);
                int destroyed = group.Count(s => s.currentState == DroneSlotState.Destroyed);

                sb.AppendLine("GizmoDeck_TooltipKindTotal".Translate(kind.label.CapitalizeFirst(), total));

                if (ready > 0) sb.AppendLine("GizmoDeck_TooltipReady".Translate(ready).Colorize(Color.green));
                if (deployed > 0) sb.AppendLine("GizmoDeck_TooltipDeployed".Translate(deployed).Colorize(ColorLibrary.Orange));
                if (manufacturing > 0) sb.AppendLine("GizmoDeck_TooltipManufacturing".Translate(manufacturing).Colorize(Color.gray));
                if (rearming > 0) sb.AppendLine("GizmoDeck_TooltipRearming".Translate(rearming).Colorize(ColorLibrary.Yellow));
                if (destroyed > 0) sb.AppendLine("GizmoDeck_TooltipDestroyed".Translate(destroyed).Colorize(ColorLibrary.Red));
            }
            return sb.ToString().TrimEnd();
        }
    }
}