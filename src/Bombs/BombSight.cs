using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>The bomb sight on the 3D HUD (bombs.md, section 4).</summary>
    internal sealed class BombSight : MonoBehaviour
    {
        // HUD units. One unit is approximately 12 pixels on a 1080p screen.
        private const float ThinLine = 0.13f, ThickLine = 0.5f, CircleLine = 0.16f, DotSize = 0.14f;
        private const float MarkerSpace = 1.3f;     // Between the flight path marker and the fall line
        private const float SmallestCircle = 1.1f, LargestCircle = 14f;
        private const float FlattestCircle = 0.5f;  // Height / width. The real area on the ground looks flatter, but then the circle is not clear.
        private const float HangingLine = 9f, BoxSpace = 1.4f, CueSpace = 2f;
        private const float Dash = 0.5f, Gap = 0.4f, DashedCircle = 0.4f;
        private const float GateHalf = 7f, GateHole = 2f, GateLine = 0.6f, GateHook = 1.2f;
        private const float ArrowHalf = 2.6f, ArrowHeight = 1.2f, ArrowStep = 1.9f, ArrowStart = 2.2f, ArrowSpeed = 1.6f;
        private const int Arrows = 3;
        private const float RingRadius = 3.6f, RingLine = 0.4f, RingOpen = 0.35f, FlashTime = 0.25f, RingClose = 1.8f;
        private const float BigText = 1.7f, SideText = 9f;
        private const float ViewUp = 14f, ViewSide = 18f; // Degrees from the nose. Farther away, an object is not on the HUD.
        private const float ViewDownInDive = 28f;         // The symbols of the units are also visible on the instrument panel.
        private const float NearFactor = 2.5f, SmallestNear = 4f; // CORE-39: the area where groups divide, compared with the circle, and in degrees
        private const float LabelSpace = 2.5f;
        private const float ChoiceInterval = 0.2f;
        private const string LinesName = "NOSim bomb sight", TextName = "NOSim bomb text";

        // The sight that the player sees now
        private static int lastFrame = -1000;
        private static SightArea? lastArea, lastLabelArea;
        private static readonly HashSet<Unit> outOfReach = new HashSet<Unit>();
        private static readonly List<Unit> selectedNow = new List<Unit>();

        private HudLines lines;
        private TextMeshPro cue, big, angle;
        private Aircraft aircraft;
        private BombRules rules;
        private DropComputer computer;
        private Vector3 marker; // The flight path marker on the HUD
        private Vector3 up;     // The direction of the sky on the HUD
        private Vector3 bottom; // The place for the text
        private bool warning;
        private LoftPlan.LoftState lastLoft;
        private Unit nextUnit;
        private float nextChoice;

        private static bool IsCurrent => Time.frameCount - lastFrame <= 1;

        internal static SightArea? Area => IsCurrent ? lastArea : null;

        internal static bool IsUnderLabel(Vector3 position) => IsCurrent && lastLabelArea.HasValue && lastLabelArea.Value.IsNear(position, 1f);

        internal static bool IsOutOfReach(Unit unit) => IsCurrent && outOfReach.Contains(unit);

        private static float Unit => HudLines.Unit;

        // ---- Preparation ----

        internal static void Show(MonoBehaviour hudPart, Aircraft aircraft, WeaponStation station, BombRules rules)
        {
            if (!hudPart.TryGetComponent(out BombSight sight))
            {
                sight = hudPart.gameObject.AddComponent<BombSight>();
                // Our sight replaces all parts of the game here.
                foreach (Renderer part in hudPart.GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            }
            sight.ShowNow(aircraft, station, rules);
        }

        private bool Create()
        {
            if (lines != null) return true;
            lines = HudLines.Create(LinesName, transform);
            if (lines == null || ThemeManager.Active == null) return false;
            cue = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            big = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            angle = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            if (cue == null) return false;
            big.fontSize *= BigText;
            return true;
        }

        private void ShowNow(Aircraft player, WeaponStation station, BombRules bombRules)
        {
            if (!Create()) return;
            aircraft = player;
            rules = bombRules;
            lastFrame = Time.frameCount;
            lastArea = lastLabelArea = null;
            outOfReach.Clear();
            warning = false;
            cue.enabled = big.enabled = angle.enabled = false;
            ShowParts(aircraft);

            lines.Begin();
            BombGuidance nuclear = BombGuidance.Nuclear;
            bool canSee = !aircraft.gearDeployed && PlaceMarker();
            if (canSee && nuclear != null && nuclear.Alive) DrawEscape(nuclear);
            else if (canSee && station.Ammo > 0)
            {
                computer = DropComputer.Get(aircraft);
                computer.Refresh(station, rules);
                switch (computer.Mode)
                {
                    case DropComputer.DropMode.Dive: DrawDive(); break;
                    case DropComputer.DropMode.Level: DrawLevel(); break;
                    case DropComputer.DropMode.Glide: DrawGlide(); break;
                }
            }
            ColorTheme theme = ThemeManager.Active.ColorTheme;
            Color color = warning ? theme.Warning : theme.AllClear;
            lines.End(color);
            cue.color = big.color = angle.color = color;
        }

        /// <summary>The parts that the HUD of the game shows with each weapon.</summary>
        private static void ShowParts(Aircraft aircraft)
        {
            const float fade = 0.2f;
            PhysicalHUDCenter center = SceneSingleton<PhysicalHUDCenter>.i;
            MeshRenderer designator = SceneSingleton<PhysicalHMDCenter>.i.TargetDesignator;
            Color clear = ThemeManager.Active.ColorTheme.AllClear;
            float distance = Vector3.Distance(center.GetHUDCenter().position, designator.transform.position);
            designator.SetColor(clear.WithAlpha(Mathf.Clamp01(distance * fade - fade)));
            designator.enabled = !aircraft.gearDeployed;
            center.FlightPathRenderer.SetColor(clear);
        }

        private bool PlaceMarker()
        {
            Vector3 velocity = aircraft.rb.linearVelocity;
            if (velocity.sqrMagnitude < 100f) return false;
            Vector3 higher = Vector3.RotateTowards(velocity.normalized, Vector3.up, 0.02f, 0f);
            if (!lines.PlaceOfDirection(velocity, out marker) || !lines.PlaceOfDirection(higher, out Vector3 above)) return false;
            up = (above - marker).normalized;
            bottom = marker;
            return true;
        }

        private bool IsInView(Vector3 direction, float down = ViewUp)
        {
            Vector3 local = aircraft.transform.InverseTransformDirection(direction.normalized);
            float height = Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg;
            return local.z > 0f && Mathf.Abs(Mathf.Atan2(local.x, local.z)) * Mathf.Rad2Deg < ViewSide && height < ViewUp && height > -down;
        }

        // ---- The three ways to drop ----

        private void DrawDive()
        {
            ImpactPoint impact = computer.Impact;
            if (!impact.Valid) return;
            Vector3 direction = impact.DirectionFrom(aircraft), place = impact.PositionFrom(aircraft);
            bool low = warning = computer.TooLow;
            if (!IsInView(direction, ViewDownInDive))
            {
                Vector3 top = marker - up * (MarkerSpace * Unit), end = top - up * (HangingLine * Unit);
                DrawThin(top, end, true);
                ShowCue(low ? BombCues.TooLow : UnitConverter.DistanceReading(impact.Distance), end - up * (CueSpace * Unit));
                return;
            }
            float radius = CircleRadius(place);
            float edge = DrawCircle(place, radius, low);
            lines.PlaceOfDirection(direction, out Vector3 center);
            Vector3 way = center - marker;
            float length = way.magnitude;
            if (length > MarkerSpace * Unit + edge) DrawThin(marker + way / length * (MarkerSpace * Unit), center - way / length * edge, low);
            if (low) ShowCue(BombCues.TooLow, bottom);
            else if (PhysicalHUDRoot.CanUpdateText || !cue.enabled) ShowCue(UnitConverter.DistanceReading(impact.Distance), bottom);
            SetArea(place, radius, !low);
        }

        private void DrawLevel()
        {
            if (!computer.TryGetNext(out DropComputer.Aim aim)) return;
            foreach (DropComputer.Aim other in computer.Aims) if (!other.InReach && other.Unit != aim.Unit) outOfReach.Add(other.Unit);
            bool low = warning = computer.TooLow;
            float time = computer.TimeToDrop(aim);
            LoftPlan.LoftState loft = computer.Loft.State;

            // The line is above the target when the path of the bomb goes over it. Wind and turns are included.
            Vector3 goal = aim.Place.ToLocalPosition(), way = goal - aircraft.transform.position, path = computer.Path;
            Vector3 flat = new Vector3(way.x, 0f, way.z);
            float turn = Mathf.Atan2(aim.Side, Mathf.Max(flat.magnitude, 1f)) * Mathf.Rad2Deg;
            float climb = Mathf.Asin(Mathf.Clamp(aircraft.rb.linearVelocity.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 bearing = Quaternion.AngleAxis(Mathf.Clamp(turn, -ViewSide, ViewSide), Vector3.up) * path;
            if (!lines.PlaceOfDirection(DirectionAt(bearing, climb), out Vector3 top)) return;
            top -= up * (MarkerSpace * Unit);

            bool inView = loft == LoftPlan.LoftState.None && IsInView(way);
            Vector3 end;
            if (inView)
            {
                lines.Place(goal, out Vector3 center);
                float radius = CircleRadius(goal);
                float edge = rules.Type == BombType.Laser || rules.Type == BombType.Stored && rules.AltitudeFuse <= 0f ? DrawTarget(center) : DrawCircle(goal, radius, low);
                end = center + (top - center).normalized * edge;
                if (Vector3.Dot(end - top, up) > 0f) end = top;
                HideLabels(goal, radius);
            }
            else
            {
                end = top - up * (HangingLine * Unit);
                bottom = end - up * (CueSpace * Unit);
            }
            DrawThin(top, end, low);
            if (!low && computer.HasSolution)
            {
                float part = Mathf.Clamp01(time / Mathf.Max(BombsPlugin.FullTime.Value, 1f));
                if (part > 0f) lines.Line(end, Vector3.Lerp(end, top, part), ThickLine);
            }
            if (low)
            {
                ShowCue(BombCues.TooLow, bottom);
                return;
            }
            if (loft == LoftPlan.LoftState.None || loft == LoftPlan.LoftState.InGate)
            {
                int left = computer.TargetsLeft;
                string text = left > 1 ? $"{BombCues.Hold}  {left}" : $"{BombCues.Hold}  {Mathf.Max(0, Mathf.CeilToInt(time))}s";
                ShowCue(HasNoLaser(aim.Unit) ? $"{text}\n{BombCues.NoLaser}" : text, bottom);
            }
            if (loft != LoftPlan.LoftState.None) DrawLoft(loft, bearing, climb, time);
            lastLoft = loft;
        }

        /// <summary>No laser can be on the target at the impact, so the bomb falls without guidance.</summary>
        private bool HasNoLaser(Unit target) => rules.Type == BombType.Laser && aircraft.GetLaserDesignator() == null && !aircraft.NetworkHQ.IsTargetLased(target);

        private static Vector3 DirectionAt(Vector3 bearing, float elevation)
        {
            float angle = elevation * Mathf.Deg2Rad;
            return bearing * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
        }

        /// <summary>BMB-34. The cues are large, because the pilot has only some seconds.</summary>
        private void DrawLoft(LoftPlan.LoftState state, Vector3 bearing, float climb, float time)
        {
            if (state != lastLoft && state != LoftPlan.LoftState.InGate) Sounds.Play(SoundCue.Loft);
            float gateAngle = BombsPlugin.LoftAngle.Value;
            Vector3 right = new Vector3(up.y, -up.x, 0f);
            if (state == LoftPlan.LoftState.Ready)
            {
                float close = 1f + (RingClose - 1f) * Mathf.Clamp01(computer.Loft.Seconds / 2f);
                if (Mathf.Repeat(Time.time, FlashTime) < FlashTime * 0.65f)
                    lines.Ellipse(marker, right * (RingRadius * close * Unit), up * (RingRadius * close * Unit), RingLine, RingOpen);
                ShowBig($"{BombCues.Loft}  {Mathf.CeilToInt(computer.Loft.Seconds)}", marker + up * ((RingRadius * RingClose + CueSpace) * Unit));
                return;
            }
            // The gate stays on the HUD, also if the correct angle is still outside of it.
            float shown = Mathf.Min(gateAngle, climb + ViewUp - 2f);
            if (!lines.PlaceOfDirection(DirectionAt(bearing, shown), out Vector3 gate)) return;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 inside = gate + right * (side * GateHole * Unit), outside = gate + right * (side * GateHalf * Unit);
                lines.Line(inside, outside, GateLine);
                lines.Line(outside, outside - up * (GateHook * Unit), GateLine);
            }
            angle.enabled = true;
            angle.text = $"{gateAngle:0}°";
            angle.transform.localPosition = gate + right * ((GateHalf + CueSpace) * Unit);
            if (state != LoftPlan.LoftState.Pull) return;

            float space = Vector3.Dot(gate - marker, up) / Unit;
            float move = Mathf.Repeat(Time.time * ArrowSpeed, 1f) * ArrowStep;
            for (int i = 0; i < Arrows; i++)
            {
                float height = ArrowStart + i * ArrowStep + move;
                if (height + ArrowHeight > space - 1f) break;
                Vector3 tip = marker + up * ((height + ArrowHeight) * Unit), side = right * (ArrowHalf * Unit), down = up * (ArrowHeight * Unit);
                float width = Mathf.Lerp(0.25f, GateLine, (float)i / (Arrows - 1));
                lines.Line(tip - side - down, tip, width);
                lines.Line(tip + side - down, tip, width);
            }
            ShowBig(BombCues.PullUp, marker + right * ((SideText + CueSpace) * Unit));
            ShowCue($"{BombCues.Hold}  {Mathf.Max(0, Mathf.CeilToInt(time))}s", bottom);
        }

        private void DrawGlide()
        {
            float maximum = computer.GlideDistance;
            int inReach = 0;
            foreach (DropComputer.Aim aim in computer.Aims)
            {
                if (!aim.InReach)
                {
                    outOfReach.Add(aim.Unit);
                    continue;
                }
                inReach++;
                Vector3 place = aim.Place.ToLocalPosition();
                if (!IsInView(place - aircraft.transform.position)) continue;
                DrawCircle(place, CircleRadius(place), false);
            }
            if (computer.Aims.Count == 0 && computer.NosePlace.HasValue)
            {
                Vector3 place = computer.NosePlace.Value.ToLocalPosition();
                bool reached = computer.CanGlideTo(computer.NosePlace.Value);
                float radius = CircleRadius(place);
                if (IsInView(place - aircraft.transform.position))
                {
                    DrawCircle(place, radius, !reached);
                    if (reached) SetArea(place, radius, rules.Type == BombType.Seeker);
                }
                inReach = reached ? 1 : 0;
            }
            if (maximum <= 0f) return;
            string state = inReach > 0 ? $"{BombCues.InRange}  {inReach}" : BombCues.OutOfRange;
            ShowCue($"{state}    {BombCues.Maximum} {UnitConverter.DistanceReading(maximum)}", marker - up * ((HangingLine + CueSpace) * Unit));
        }

        /// <summary>BMB-29</summary>
        private void DrawEscape(BombGuidance bomb)
        {
            float distance = bomb.DistanceTo(aircraft), safe = bomb.SafeDistance;
            warning = distance < safe;
            Vector3 top = marker - up * (MarkerSpace * Unit), end = top - up * (HangingLine * Unit);
            DrawThin(top, end, false);
            if (warning) lines.Line(end, Vector3.Lerp(end, top, (safe - distance) / safe), ThickLine);
            Vector3 place = end - up * (CueSpace * Unit);
            string word = warning ? BombCues.TooClose : BombCues.Safe;
            ShowCue($"{UnitConverter.DistanceReading(distance)}\n{word}  {Mathf.Max(0, Mathf.CeilToInt(bomb.Seconds))}s", place);
        }

        // ---- Parts ----

        private void DrawThin(Vector3 from, Vector3 to, bool dashed)
        {
            if (dashed) lines.DashedLine(from, to, ThinLine, Dash, Gap);
            else lines.Line(from, to, ThinLine);
        }

        /// <summary>The bomb does not look for units, so there is no circle. The line ends above the symbol of the target.</summary>
        private float DrawTarget(Vector3 center)
        {
            bottom = center - up * ((BoxSpace + CueSpace) * Unit);
            return BoxSpace * Unit;
        }

        /// <summary>The radius on the ground, in meters.</summary>
        private float CircleRadius(Vector3 place)
        {
            switch (rules.Type)
            {
                case BombType.Submunitions: return rules.SearchArea;
                case BombType.Unguided: return rules.KillRadius;
                case BombType.Stored: return rules.AltitudeFuse > 0f ? rules.KillRadius : 0f;
                case BombType.Laser: return 0f;
                default:
                    Vector3 end = rules.Glides ? aircraft.rb.linearVelocity : computer.EndVelocity;
                    return rules.CorrectionRadius(end.magnitude, place.ToGlobalPosition().y);
            }
        }

        /// <summary>The circle has the width of the real area. Returns the distance from its center to its upper side.</summary>
        private float DrawCircle(Vector3 place, float radius, bool dashed)
        {
            Vector3 way = place - aircraft.transform.position;
            float distance = Mathf.Max(way.magnitude, 1f);
            float width = Mathf.Clamp(radius / distance * SceneSingleton<PhysicalHUDRoot>.i.BaseCollimationDistance, SmallestCircle, LargestCircle) * Unit;
            float height = width * Mathf.Max(-way.y / distance, FlattestCircle);
            lines.Place(place, out Vector3 center);
            Vector3 right = new Vector3(up.y, -up.x, 0f);
            lines.Ellipse(center, right * width, up * height, CircleLine, dashed ? DashedCircle : 0f);
            if (rules.Type != BombType.Unguided) lines.Diamond(center, DotSize);
            bottom = center - up * (height + CueSpace * Unit);
            return height;
        }

        /// <summary>For the symbols of the units: the groups divide near the circle, and the units that the bomb hits are filled.</summary>
        private void SetArea(Vector3 place, float radius, bool choosesUnit)
        {
            Vector3 eye = aircraft.transform.position;
            float size = HideLabels(place, radius);
            if (choosesUnit && rules.Type == BombType.Seeker && Time.timeSinceLevelLoad >= nextChoice)
            {
                nextChoice = Time.timeSinceLevelLoad + ChoiceInterval;
                selectedNow.Clear();
                foreach (Unit unit in aircraft.weaponManager.GetTargetList()) if (unit != null) selectedNow.Add(unit);
                nextUnit = BombGuidance.Choose(place.ToGlobalPosition(), radius, selectedNow, null, false, aircraft.NetworkHQ);
            }
            bool showsUnit = choosesUnit && rules.Type == BombType.Seeker;
            bool showsArea = rules.Type == BombType.Unguided || rules.Type == BombType.Submunitions || (rules.Type == BombType.Stored && rules.AltitudeFuse > 0f);
            lastArea = new SightArea(eye, place, Mathf.Max(size * NearFactor, SmallestNear), radius, !showsArea, showsUnit ? nextUnit : null);
        }

        /// <summary>The name of a unit must not cover the sight. Returns the size of the circle in degrees.</summary>
        private float HideLabels(Vector3 place, float radius)
        {
            Vector3 eye = aircraft.transform.position;
            float size = Mathf.Atan(radius / Mathf.Max(Vector3.Distance(eye, place), 1f)) * Mathf.Rad2Deg;
            float space = Mathf.Atan(LabelSpace / SceneSingleton<PhysicalHUDRoot>.i.BaseCollimationDistance) * Mathf.Rad2Deg;
            lastLabelArea = new SightArea(eye, place, size + space, 0f, true, null);
            return size;
        }

        private void ShowCue(string text, Vector3 place)
        {
            cue.enabled = true;
            if (cue.text != text) cue.text = text;
            cue.transform.localPosition = place;
        }

        private void ShowBig(string text, Vector3 place)
        {
            big.enabled = true;
            if (big.text != text) big.text = text;
            big.transform.localPosition = place;
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDBombingState), nameof(PhysicalHUDBombingState.UpdateWeaponDisplay))]
    internal static class ReplaceBombSight
    {
        private static bool Prefix(PhysicalHUDBombingState __instance, Aircraft aircraft, WeaponStation ___weaponStation) => Try(__instance, aircraft, ___weaponStation);

        /// <summary>Returns true if the HUD of the game must stay.</summary>
        internal static bool Try(MonoBehaviour hudPart, Aircraft aircraft, WeaponStation station)
        {
            if (!(Weapons.Get(station) is BombRules rules) || !GameManager.IsLocalAircraft(aircraft)) return true;
            BombSight.Show(hudPart, aircraft, station, rules);
            return false;
        }
    }

    /// <summary>The game shows glide bombs as missiles.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMissileState), nameof(PhysicalHUDMissileState.UpdateWeaponDisplay))]
    internal static class ReplaceGlideSight
    {
        private static bool Prefix(PhysicalHUDMissileState __instance, Aircraft aircraft, WeaponStation ___weaponStation) => ReplaceBombSight.Try(__instance, aircraft, ___weaponStation);
    }
}
