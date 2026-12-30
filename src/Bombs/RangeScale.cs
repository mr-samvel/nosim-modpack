using NOSim.Core;
using TMPro;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>BMB-41: a vertical scale with the target and the limits of the bomb. The aircraft is at its lower end.</summary>
    internal sealed class RangeScale
    {
        // HUD units from the center of the HUD. The scale is between the pitch lines and the altitude.
        private const float Side = 18f, Top = -3.6f, Height = 13.5f;
        private const float ThinLine = 0.13f, Tick = 0.55f, TickLine = 0.28f, ArrowLength = 1.1f, ArrowHalf = 0.6f, ArrowSpace = 0.35f;
        private const float TextSpace = 0.9f, TextSize = 0.75f, TextHeight = 1.4f;
        private const float Space = 1.4f; // The length of the scale / the farthest limit
        private const string NearName = "NOSim range near", LoftName = "NOSim range loft";

        private TextMeshPro near, loft;

        internal bool Create(Transform parent)
        {
            near = CreateLabel(NearName, parent);
            loft = CreateLabel(LoftName, parent);
            if (near == null || loft == null) return false;
            loft.text = BombCues.Loft;
            return true;
        }

        private static TextMeshPro CreateLabel(string name, Transform parent)
        {
            TextMeshPro label = Hud.CreateText(name, parent, TextAlignmentOptions.Left);
            if (label == null) return null;
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.fontSize *= TextSize;
            return label;
        }

        internal void Hide() => near.enabled = loft.enabled = false;

        internal void SetColor(Color color) => near.color = loft.color = color;

        /// <param name="center">The center of the HUD.</param>
        /// <param name="name">The name of the nearer limit.</param>
        /// <param name="limit">Meters. At this distance, the bomb reaches the target without a loft.</param>
        /// <param name="loftLimit">Meters, or 0 if a loft does not help.</param>
        /// <param name="target">Meters to the target.</param>
        internal void Draw(HudLines lines, HudLines targetLines, Vector3 center, string name, float limit, float loftLimit, float target)
        {
            float unit = HudLines.Unit, longest = Mathf.Max(limit, loftLimit) * Space;
            if (longest <= 0f) return;
            Vector3 bottom = center + new Vector3(Side, Top - Height, 0f) * unit;
            Vector3 At(float distance) => bottom + Vector3.up * (Mathf.Clamp01(distance / longest) * Height * unit);
            lines.Line(bottom, bottom + Vector3.up * (Height * unit), ThinLine);

            Vector3 place = At(limit);
            Mark(lines, near, place, place);
            if (near.text != name) near.text = name;
            if (loftLimit > 0f)
            {
                Vector3 loftPlace = At(loftLimit), label = loftPlace;
                label.y = Mathf.Max(label.y, place.y + TextHeight * unit); // The two names do not cover each other.
                Mark(lines, loft, loftPlace, label);
            }
            Vector3 tip = At(target) + Vector3.left * (ArrowSpace * unit);
            targetLines.Arrow(tip, tip + Vector3.left * (ArrowLength * unit), ArrowHalf);
        }

        private static void Mark(HudLines lines, TextMeshPro label, Vector3 place, Vector3 labelPlace)
        {
            Vector3 half = Vector3.right * (Tick * HudLines.Unit);
            lines.Line(place - half, place + half, TickLine);
            label.enabled = true;
            label.transform.localPosition = labelPlace + Vector3.right * (TextSpace * HudLines.Unit);
        }
    }
}
