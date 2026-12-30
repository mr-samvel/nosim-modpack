using System;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The range scale of the game for missiles, with our own limits. It has the same place and the same symbols for all weapons.
    /// The upper end is the farthest limit. A mark on the scale shows a nearer limit.
    /// </summary>
    public sealed class RangeLadder
    {
        private static readonly AccessTools.FieldRef<PhysicalHUDRoot, GameObject> physicalMissilePrefab = AccessTools.FieldRefAccess<PhysicalHUDRoot, GameObject>(nameof(physicalMissilePrefab));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer[]> ladderImages = Part<MeshRenderer[]>(nameof(ladderImages));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer> noEscapeMark = Part<MeshRenderer>(nameof(noEscapeMark));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer> maxDistImage = Part<MeshRenderer>(nameof(maxDistImage));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer> minDistImage = Part<MeshRenderer>(nameof(minDistImage));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer> distSpanImage = Part<MeshRenderer>(nameof(distSpanImage));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> maxRangeText = Part<TextMeshPro>(nameof(maxRangeText));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> minRangeText = Part<TextMeshPro>(nameof(minRangeText));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> noEscapeRangeText = Part<TextMeshPro>(nameof(noEscapeRangeText));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> targetText = Part<TextMeshPro>(nameof(targetText));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> rMaxTransform = Part<Transform>(nameof(rMaxTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> rMinTransform = Part<Transform>(nameof(rMinTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> rNETransform = Part<Transform>(nameof(rNETransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> outRangeTransform = Part<Transform>(nameof(outRangeTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> maxTargetDistTransform = Part<Transform>(nameof(maxTargetDistTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> minTargetDistTransform = Part<Transform>(nameof(minTargetDistTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> targetDistSpanTransform = Part<Transform>(nameof(targetDistSpanTransform));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, Transform> avgDistTransform = Part<Transform>(nameof(avgDistTransform));

        private const string RefreshTextSizes = "RefreshTextSizes"; // The compiler cannot examine this name.
        /// <summary>The text size that the player set in the options.</summary>
        private static readonly Action<PhysicalHUDMissileState> useTextSizes = AccessTools.MethodDelegate<Action<PhysicalHUDMissileState>>(AccessTools.Method(typeof(PhysicalHUDMissileState), RefreshTextSizes));

        private const string MinimumName = "MIN";
        private const float ShortestSpan = 0.2f; // The original value
        private const float MarkTextShift = 0.4f; // HUD units. Our names are longer than the original one, and the altitude is beside them.

        private readonly PhysicalHUDMissileState part;
        private readonly GameObject copy; // Null if the HUD part of the weapon has the scale
        private (bool Visible, bool Mark, bool Minimum)? shown;
        private int lastDrawing = -1;

        private static AccessTools.FieldRef<PhysicalHUDMissileState, T> Part<T>(string name) => AccessTools.FieldRefAccess<PhysicalHUDMissileState, T>(name);

        /// <summary>One limit of the weapon.</summary>
        public readonly struct Limit
        {
            public readonly string Name;
            /// <summary>Meters, or 0 if there is no limit.</summary>
            public readonly float Distance;

            public Limit(string name, float distance)
            {
                Name = name;
                Distance = distance;
            }

            internal string Text => $"{Name}\n{UnitConverter.DistanceReading(Distance)}";
        }

        private RangeLadder(PhysicalHUDMissileState part, GameObject copy)
        {
            this.part = part;
            this.copy = copy;
            noEscapeRangeText(part).transform.localPosition += Vector3.left * MarkTextShift;
        }

        /// <param name="hudPart">The HUD part of the weapon. The HUD must be ready.</param>
        public static RangeLadder Create(Transform hudPart)
        {
            if (hudPart.TryGetComponent(out PhysicalHUDMissileState own)) return new RangeLadder(own, null);
            GameObject copy = UnityEngine.Object.Instantiate(physicalMissilePrefab(SceneSingleton<PhysicalHUDRoot>.i), hudPart.parent);
            foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            PhysicalHUDMissileState part = copy.GetComponent<PhysicalHUDMissileState>();
            useTextSizes(part);
            return new RangeLadder(part, copy);
        }

        public void Remove()
        {
            if (copy != null) UnityEngine.Object.Destroy(copy);
        }

        /// <summary>Call it at the end of each frame. It hides the scale if there was no drawing.</summary>
        public void End()
        {
            if (lastDrawing != Time.frameCount) Show(false, false, false);
        }

        /// <summary>A text is slow when it goes off and on. Thus we change the parts only if it is necessary.</summary>
        private void Show(bool visible, bool mark, bool minimum)
        {
            if (part == null || shown == (visible, mark, minimum)) return;
            shown = (visible, mark, minimum);
            foreach (MeshRenderer image in ladderImages(part)) image.enabled = visible;
            maxDistImage(part).enabled = minDistImage(part).enabled = distSpanImage(part).enabled = visible;
            noEscapeMark(part).enabled = visible && mark;
            Show(maxRangeText(part), visible);
            Show(targetText(part), visible);
            Show(noEscapeRangeText(part), visible && mark);
            Show(minRangeText(part), visible && minimum);
        }

        /// <summary>The sight first hides all renderers of the HUD part. The text itself does not know this.</summary>
        private static void Show(TextMeshPro text, bool visible) => text.enabled = text.renderer.enabled = visible;

        /// <param name="far">The upper end of the scale.</param>
        /// <param name="near">A mark on the scale. It can be empty.</param>
        /// <param name="minimum">Meters. 0: the scale starts at the aircraft.</param>
        /// <param name="nearest">Meters to the nearest target.</param>
        /// <param name="farthest">Meters to the farthest target.</param>
        public void Draw(in Limit far, in Limit near, float minimum, float nearest, float farthest)
        {
            if (far.Distance <= minimum) return;
            lastDrawing = Time.frameCount;
            Show(true, near.Distance > 0f, minimum > 0f);
            float longest = far.Distance;
            Vector3 bottom = rMinTransform(part).localPosition, top = rMaxTransform(part).localPosition, outside = outRangeTransform(part).localPosition;
            // The same rule as in the game: above the upper end, the scale continues for one more range.
            Vector3 At(float distance) => distance < longest
                ? Vector3.Lerp(bottom, top, (distance - minimum) / (longest - minimum))
                : Vector3.Lerp(top, outside, (distance - longest) / longest);

            Vector3 low = At(nearest), high = At(farthest);
            maxTargetDistTransform(part).localPosition = high;
            minTargetDistTransform(part).localPosition = low;
            avgDistTransform(part).localPosition = (low + high) / 2f;
            Transform span = targetDistSpanTransform(part);
            span.localPosition = new Vector3(span.localPosition.x, (low.y + high.y) / 2f, span.localPosition.z);
            span.localScale = new Vector3(span.localScale.x, Mathf.Max(ShortestSpan, Mathf.Abs(high.y - low.y)), 1f);
            if (near.Distance > 0f) rNETransform(part).localPosition = At(near.Distance);

            if (!PhysicalHUDRoot.CanUpdateText) return;
            maxRangeText(part).text = far.Text;
            if (near.Distance > 0f) noEscapeRangeText(part).text = near.Name; // A distance would cover the altitude.
            if (minimum > 0f) minRangeText(part).text = new Limit(MinimumName, minimum).Text;
        }
    }
}
