using System;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The parts of the missile HUD of the game that all weapons have at the same place (HUD-6 and HUD-8):
    /// the range scale, the launch text, the large cross and the countdown.
    /// Call the parts that you need in each frame, then End. The other parts are then hidden.
    /// </summary>
    public sealed class LaunchPanel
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

        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, TextMeshPro> hint = Part<TextMeshPro>(nameof(hint));
        private static readonly AccessTools.FieldRef<PhysicalHUDMissileState, MeshRenderer> noShoot = Part<MeshRenderer>(nameof(noShoot));

        private const string RefreshTextSizes = "RefreshTextSizes"; // The compiler cannot examine this name.
        /// <summary>The text size that the player set in the options.</summary>
        private static readonly Action<PhysicalHUDMissileState> useTextSizes = AccessTools.MethodDelegate<Action<PhysicalHUDMissileState>>(AccessTools.Method(typeof(PhysicalHUDMissileState), RefreshTextSizes));

        public const string MaximumName = "MAX";
        private const string MinimumName = "MIN", CountdownName = "NOSim countdown";
        private const float CountdownSpace = 1.8f, CountdownSide = 0.5f, CountdownSize = 1.4f; // HUD units below the scale and to its right, and compared with the launch text
        private const int SecondsPerMinute = 60;
        private const float ShortestSpan = 0.2f; // The original value
        private const float MarkTextShift = 0.4f; // HUD units. Our names are longer than the original one, and the altitude is beside them.

        private readonly PhysicalHUDMissileState part;
        private readonly GameObject copy; // Null if the HUD part of the weapon has the scale
        private (bool Visible, bool Mark, bool Minimum)? shown;
        private readonly TargetDistance targetDistance = new TargetDistance();
        private readonly TextMeshPro countdown;
        private int lastDrawing = -1, textFrame = -1, crossFrame = -1, countdownFrame = -1;
        private int shownSeconds = -1;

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

        private LaunchPanel(PhysicalHUDMissileState part, GameObject copy)
        {
            this.part = part;
            this.copy = copy;
            noEscapeRangeText(part).transform.localPosition += Vector3.left * MarkTextShift;
            countdown = Hud.CreateText(CountdownName, part.transform, TextAlignmentOptions.Center);
            countdown.fontSize *= CountdownSize;
            countdown.transform.localPosition = part.transform.InverseTransformPoint(rMinTransform(part).position) + new Vector3(CountdownSide, -CountdownSpace, 0f);
            Show(countdown, false);
        }

        /// <param name="hudPart">The HUD part of the weapon. The HUD must be ready.</param>
        public static LaunchPanel Create(Transform hudPart)
        {
            if (hudPart.TryGetComponent(out PhysicalHUDMissileState own)) return new LaunchPanel(own, null);
            GameObject copy = UnityEngine.Object.Instantiate(physicalMissilePrefab(SceneSingleton<PhysicalHUDRoot>.i), hudPart.parent);
            foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            PhysicalHUDMissileState part = copy.GetComponent<PhysicalHUDMissileState>();
            useTextSizes(part);
            return new LaunchPanel(part, copy);
        }

        public void Remove()
        {
            if (copy != null) UnityEngine.Object.Destroy(copy);
        }

        /// <summary>Call it at the end of each frame. It hides the parts that you did not use.</summary>
        public void End()
        {
            if (part == null) return;
            int frame = Time.frameCount;
            if (lastDrawing != frame) Show(false, false, false);
            if (textFrame != frame) Show(hint(part), false);
            if (countdownFrame != frame) Show(countdown, false);
            noShoot(part).enabled = crossFrame == frame;
        }

        /// <summary>HUD-10: the scale for one target and a weapon with one limit.</summary>
        public void Draw(string limitName, SimAircraft sim, WeaponStation station, Unit target)
        {
            if (!sim.Aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known)) return;
            TargetRequirements limits = station.WeaponInfo.targetRequirements;
            float distance = FastMath.Distance(known, sim.Aircraft.GlobalPosition());
            Draw(new Limit(limitName, Mathf.Min(limits.maxRange, sim.KinematicRange(station, target, known))), default, limits.minRange, distance, distance);
        }

        /// <summary>The place of the launch text on this part of the HUD.</summary>
        public Vector3 TextPlaceOn(Transform hudPart) => hudPart.InverseTransformPoint(hint(part).transform.position);

        /// <summary>HUD-1: the launch text.</summary>
        public void Text(string text, bool warning = false)
        {
            textFrame = Time.frameCount;
            TextMeshPro cue = hint(part);
            if (cue.text != text) cue.text = text;
            cue.color = ColorOf(warning);
            Show(cue, true);
        }

        /// <summary>HUD-3: a press of the trigger does not launch the weapon now.</summary>
        public void Cross() => crossFrame = Time.frameCount;

        /// <summary>HUD-8</summary>
        public void Countdown(float seconds, bool warning = false)
        {
            countdownFrame = Time.frameCount;
            int whole = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (whole != shownSeconds) countdown.text = $"{whole / SecondsPerMinute}:{whole % SecondsPerMinute:00}";
            shownSeconds = whole;
            countdown.color = ColorOf(warning);
            Show(countdown, true);
        }

        private static Color ColorOf(bool warning) => warning ? ThemeManager.Active.ColorTheme.Warning : ThemeManager.Active.ColorTheme.AllClear;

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
        private static void Show(TextMeshPro text, bool visible)
        {
            if (text.enabled != visible) text.enabled = visible;
            if (text.renderer.enabled != visible) text.renderer.enabled = visible;
        }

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
            targetDistance.Write(targetText(part), nearest, farthest);
            maxRangeText(part).text = far.Text;
            if (near.Distance > 0f) noEscapeRangeText(part).text = near.Name; // A distance would cover the altitude.
            if (minimum > 0f) minRangeText(part).text = new Limit(MinimumName, minimum).Text;
        }
    }

    /// <summary>HUD-10: the range scale shows the distance beside its arrow. The game shows only "TGT".</summary>
    internal sealed class TargetDistance
    {
        private const float Step = 50f, NearStep = 10f; // Meters. A text is slow, so it changes only after a step.

        private const string Kilometers = "km", NauticalMiles = "nm"; // As in UnitConverter of the game

        private int lastNearest = -1, lastFarthest = -1;

        /// <summary>With more than one target, the upper number is the farthest one and the lower number is the nearest one.</summary>
        internal void Write(TextMeshPro text, float nearest, float farthest)
        {
            int near = Round(nearest), far = Round(farthest);
            if (near == lastNearest && far == lastFarthest) return;
            lastNearest = near;
            lastFarthest = far;
            string low = Reading(near), high = Reading(far);
            text.text = low == high ? low : $"{high}\n{low}";
        }

        /// <summary>There is little space beside the pitch ladder, and the end of the scale shows the unit. Thus only the small units stay.</summary>
        private static string Reading(int distance)
        {
            string text = UnitConverter.DistanceReading(distance);
            return text.EndsWith(Kilometers) || text.EndsWith(NauticalMiles) ? text.Substring(0, text.Length - Kilometers.Length) : text;
        }

        private static int Round(float distance)
        {
            float step = distance > Units.MetersPerKilometer ? Step : NearStep;
            return Mathf.RoundToInt(Mathf.Floor(distance / step) * step);
        }
    }
}
