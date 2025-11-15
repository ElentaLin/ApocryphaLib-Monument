using UnityEngine;
using Verse;

namespace ApocryphaLib
{
    [StaticConstructorOnStartup]
    public class Gizmo_HeatBar : Gizmo
    {
        public CompWeaponHeat heatComp;
        private static readonly Texture2D EmptyBarTex = SolidColorMaterials.NewSolidColorTexture(new Color(0.03f, 0.035f, 0.05f, 1f));
        public Color CurrentBarColor
        {
            get
            {
                if (heatComp.IsOverheated) return heatComp.Props.barColorOverheated;

                float heatPercent = heatComp.HeatPercent;
                if (heatPercent >= 0.8f) return heatComp.Props.barColorDanger;
                if (heatPercent >= 0.5f) return heatComp.Props.barColorWarning;

                return heatComp.Props.barColorNormal;
            }
        }
        public Gizmo_HeatBar() { this.Order = -101f; }
        public override float GetWidth(float maxWidth) => 140f;
        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            Rect overRect = new Rect(topLeft.x, topLeft.y, this.GetWidth(maxWidth), 75f);

            int windowID = Gen.HashCombineInt(1523289474, heatComp.parent.thingIDNumber);

            Find.WindowStack.ImmediateWindow(windowID, overRect, WindowLayer.GameUI, delegate
            {
                Rect rect = overRect.AtZero().ContractedBy(6f);
                Rect labelRect = rect;
                labelRect.height = overRect.height / 2f;
                Text.Font = GameFont.Tiny;
                Widgets.Label(labelRect, "HeatBar_Title".Translate());
                Rect barRect = rect;
                barRect.yMin = overRect.height / 2f;
                Color originalColor = GUI.color;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;

                switch (heatComp.state)
                {
                    case HeatState.ForcedDissipating:
                        {
                            Texture2D ventBarTex = SolidColorMaterials.NewSolidColorTexture(heatComp.Props.barColorVenting);
                            float remainingHeatPercent = heatComp.heatOnVentStart > 0.01f ? heatComp.currentHeat / heatComp.heatOnVentStart : 0f;
                            Widgets.FillableBar(barRect, remainingHeatPercent, ventBarTex, EmptyBarTex, true);
                            Widgets.Label(barRect, "HeatBar_Venting".Translate());
                            break;
                        }
                    case HeatState.Overheated:
                        {
                            Texture2D cooldownBarTex = SolidColorMaterials.NewSolidColorTexture(heatComp.Props.barColorOverheated);
                            float cooldownPercent = 1f - ((float)heatComp.OverheatTicksLeft / (float)heatComp.Props.overheatDurationTicks);
                            Widgets.FillableBar(barRect, cooldownPercent, cooldownBarTex, EmptyBarTex, false);
                            string label = "HeatBar_Overheated".Translate(heatComp.OverheatTicksLeft.TicksToSeconds().ToString("F1"));
                            Widgets.Label(barRect, label);
                            break;
                        }
                    default:
                        {
                            Texture2D fullBarTex = SolidColorMaterials.NewSolidColorTexture(this.CurrentBarColor);
                            Widgets.FillableBar(barRect, heatComp.HeatPercent, fullBarTex, EmptyBarTex, false);
                            Widgets.Label(barRect, heatComp.currentHeat.ToString("F0") + " / " + heatComp.Props.maxHeat.ToString("F0"));
                            break;
                        }
                }

                GUI.color = originalColor;
                Text.Anchor = TextAnchor.UpperLeft;
            });
            return new GizmoResult(GizmoState.Clear);
        }
    }
}