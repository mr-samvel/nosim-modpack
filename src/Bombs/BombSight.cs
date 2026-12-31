using System.Collections.Generic;
using NOSim.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOSim.Bombs
{
    /// <summary>The bomb sight on the 3D HUD (bombs.md, section 4).</summary>
    internal sealed class BombSight : WeaponSight
    {
        // HUD units. One unit is approximately 12 pixels on a 1080p screen.
        private const float ThinLine = 0.13f, ThickLine = 0.5f, CircleLine = 0.16f, DotSize = 0.14f;
        private const float MarkerSpace = 1.3f;     // Between the flight path marker and the fall line
        private const float SmallestCircle = 1.1f, LargestCircle = 14f;
        private const float FlattestCircle = 0.5f;  // Height / width. The real area on the ground looks flatter, but then the circle is not clear.
        private const float HangingLine = 9f, BoxSpace = 1.4f, CueSpace = 2f, GateSpace = 1.8f;
        private const float Dash = 0.5f, Gap = 0.4f, DashedCircle = 0.4f;
        private const float GateHalf = 7f, GateHole = 2f, GateLine = 0.6f, GateHook = 1.2f;
        private const float ArrowHalf = 2.6f, ArrowHeight = 1.2f, ArrowStep = 1.9f, ArrowStart = 2.2f, ArrowSpeed = 1.6f;
        private const int Arrows = 3;
        private const float LargestRing = 6.5f, MarkerRadius = 0.9f, RingLine = 0.4f, RingOpen = 0.35f, FlashTime = 0.25f;
        private const float StapleTime = 5f, StapleHalf = 1.7f, StapleHook = 0.7f, StapleLine = 0.25f; // HUD-9
        private const float CrossedSize = 0.6f;
        private const float ViewUp = 14f, ViewSide = 18f; // Degrees from the nose. Farther away, an object is not on the HUD.
        private const float ViewDownInDive = 28f;         // The symbols of the units are also visible on the instrument panel.
        private const float NearFactor = 2.5f, SmallestNear = 4f; // CORE-39: the area where groups divide, compared with the circle, and in degrees
        private const float LabelSpace = 2.5f;
        private const float ChoiceInterval = 0.2f;
        private const float ChevronHalf = 0.9f, ChevronStep = 2.1f, ChevronStart = 3.6f;
        private const string LinesName = "NOSim bomb sight", TextName = "NOSim bomb text";

        private readonly HashSet<Unit> outOfReach = new HashSet<Unit>();
        private readonly List<Unit> selectedNow = new List<Unit>();

        private HudLines lines;
        private LaunchPanel panel;
        private TextMeshPro distance, angle;
        private BombRules rules;
        private DropComputer computer;
        private Vector3 marker; // The flight path marker on the HUD
        private Vector3 up;     // The direction of the sky on the HUD
        private Vector3 bottom; // The place for the text
        private bool warning;
        private LoftPlan.LoftState lastLoft;
        private Unit nextUnit;
        private float nextChoice;

        public override bool IsOutOfReach(Unit target) => outOfReach.Contains(target);

        private static float Unit => HudLines.Unit;

        // ---- Preparation ----

        protected override bool Create(WeaponRules weaponRules)
        {
            if (ThemeManager.Active == null || SceneSingleton<PhysicalHUDRoot>.i == null) return false;
            // Our sight replaces all parts of the game here.
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            distance = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            if (distance == null) return false;
            angle = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            panel = LaunchPanel.Create(transform);
            lines = HudLines.Create(LinesName, transform);
            return true;
        }

        protected override void DrawSight(WeaponRules weaponRules)
        {
            rules = (BombRules)weaponRules;
            outOfReach.Clear();
            warning = false;
            distance.enabled = angle.enabled = false;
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
            panel.End();
            distance.color = angle.color = color;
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
            if (low) panel.Text(BombCues.TooLow, true);
            if (!IsInView(direction, ViewDownInDive))
            {
                Vector3 top = marker - up * (MarkerSpace * Unit), end = top - up * (HangingLine * Unit);
                DrawThin(top, end, true);
                DrawStaple(top, end);
                if (low) DrawCross(end);
                ShowDistance(impact.Distance, end - up * (CueSpace * Unit));
                return;
            }
            float radius = CircleRadius(place);
            float edge = DrawCircle(place, radius, crossed: low);
            lines.PlaceOfDirection(direction, out Vector3 center);
            Vector3 way = center - marker;
            float length = way.magnitude;
            if (length > MarkerSpace * Unit + edge)
            {
                Vector3 from = marker + way / length * (MarkerSpace * Unit), to = center - way / length * edge;
                DrawThin(from, to, low);
                DrawStaple(from, to);
            }
            ShowDistance(impact.Distance, bottom);
            ShowArea(place, radius, !low);
        }

        private void DrawLevel()
        {
            ref readonly DropComputer.Approach next = ref computer.Next;
            if (!next.Valid) return;
            DropComputer.Aim aim = next.Aim;
            foreach (DropComputer.Aim other in computer.Aims) if (!other.InReach && other.Unit != aim.Unit) outOfReach.Add(other.Unit);
            float time = computer.TimeToDrop(aim);
            LoftPlan.LoftState loft = computer.Loft.State;
            bool pulls = loft != LoftPlan.LoftState.None && loft != LoftPlan.LoftState.Waits, holdsForLoft = pulls || (loft == LoftPlan.LoftState.Waits && computer.CanLoft);
            bool low = warning = computer.TooLow && (next.InWindow || loft == LoftPlan.LoftState.InGate);
            DrawScale(BombCues.Drop, 0f);

            // The line is above the target when the path of the bomb goes over it. Wind and turns are included.
            Vector3 goal = aim.Place.ToLocalPosition(), way = goal - aircraft.transform.position, bearing = BearingOf(next.Turn);
            float climb = Climb;
            if (!lines.PlaceOfDirection(DirectionAt(bearing, climb), out Vector3 top)) return;
            top -= up * (MarkerSpace * Unit);

            Vector3 end;
            if (!pulls && IsInView(way))
            {
                lines.Place(goal, out Vector3 center);
                float radius = CircleRadius(goal);
                float edge = rules.Type == BombType.Laser || rules.Type == BombType.Stored && rules.AltitudeFuse <= 0f ? DrawTarget() : DrawCircle(goal, radius, crossed: low);
                end = center + (top - center).normalized * edge;
                if (Vector3.Dot(end - top, up) > 0f) end = top;
                HideLabelsAt(goal, radius);
            }
            else end = top - up * (HangingLine * Unit);
            DrawThin(top, end, low || !next.OnCourse);
            if (!next.OnCourse)
            {
                DrawSteer(next.Turn);
                lastLoft = LoftPlan.LoftState.None;
                return;
            }
            if (!low && (next.InWindow || loft == LoftPlan.LoftState.Pull || loft == LoftPlan.LoftState.InGate))
            {
                float part = Mathf.Clamp01(time / Mathf.Max(BombsPlugin.FullTime.Value, 1f));
                if (part > 0f) lines.Line(end, Vector3.Lerp(end, top, part), ThickLine);
            }
            if (holdsForLoft) DrawLoft(loft, bearing, climb);
            else lastLoft = LoftPlan.LoftState.None;
            if (low) panel.Text(BombCues.TooLow, true);
            else if (holdsForLoft) panel.Text(BombCues.Loft);
            else if (next.InWindow) panel.Text(HasNoLaser(aim.Unit) ? LaunchCue.NoLaser.Text : BombCues.Hold);
            else if (!computer.CanLoft) ShowNoRange();
            if (next.InWindow && !holdsForLoft) panel.Countdown(time, low);
        }

        // ---- Course, range and texts, for all bombs ----

        /// <summary>The climb of the aircraft in degrees.</summary>
        private float Climb => Mathf.Asin(Mathf.Clamp(aircraft.rb.linearVelocity.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;

        private Vector3 BearingOf(float turn) => Quaternion.AngleAxis(Mathf.Clamp(turn, -ViewSide, ViewSide), Vector3.up) * computer.Path;

        /// <summary>BMB-40: the arrows show the side, and the cross tells that a press does not drop a bomb.</summary>
        private void DrawSteer(float turn)
        {
            Vector3 side = new Vector3(up.y, -up.x, 0f) * (Mathf.Sign(turn) * Unit);
            for (int i = 0; i < Arrows; i++)
            {
                Vector3 tip = marker + side * (ChevronStart + i * ChevronStep), back = side * ChevronHalf, high = up * (ChevronHalf * Unit);
                float width = Mathf.Lerp(0.2f, 0.45f, (float)i / (Arrows - 1));
                lines.Line(tip - back + high, tip, width);
                lines.Line(tip - back - high, tip, width);
            }
            panel.Text(BombCues.Steer);
            panel.Cross();
        }

        /// <summary>BMB-41</summary>
        /// <param name="name">The name of the limit without a loft.</param>
        private void DrawScale(string name, float minimum)
        {
            ref readonly DropComputer.Approach next = ref computer.Next;
            LaunchPanel.Limit reach = new LaunchPanel.Limit(name, computer.Reach), loft = new LaunchPanel.Limit(BombCues.Loft, computer.LoftReach);
            // In a climb, the normal limit can become larger than the loft.
            if (loft.Distance > reach.Distance) panel.Draw(loft, reach, minimum, next.Nearest, next.Farthest);
            else panel.Draw(reach, default, minimum, next.Nearest, next.Farthest);
        }

        private void OnDestroy() => panel?.Remove();

        /// <summary>No laser can be on the target at the impact, so the bomb falls without guidance.</summary>
        private bool HasNoLaser(Unit target) => rules.Type == BombType.Laser && aircraft.GetLaserDesignator() == null && !aircraft.NetworkHQ.IsTargetLased(target);

        private static Vector3 DirectionAt(Vector3 bearing, float elevation)
        {
            float angle = elevation * Mathf.Deg2Rad;
            return bearing * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
        }

        /// <summary>BMB-34. The cues are large, because the pilot has only some seconds.</summary>
        private void DrawLoft(LoftPlan.LoftState state, Vector3 bearing, float climb)
        {
            if (state != lastLoft && (state == LoftPlan.LoftState.Ready || state == LoftPlan.LoftState.Pull)) Sounds.Play(SoundCue.Loft);
            lastLoft = state;
            float gateAngle = BombsPlugin.LoftAngle.Value;
            Vector3 right = new Vector3(up.y, -up.x, 0f);
            if (state == LoftPlan.LoftState.Ready && Mathf.Repeat(Time.time, FlashTime) < FlashTime * 0.65f)
            {
                // The ring closes fully onto the marker. Then the pilot pulls up.
                float ring = Mathf.Lerp(MarkerRadius, LargestRing, computer.Loft.Seconds / LoftPlan.Warning) * Unit;
                lines.Ellipse(marker, right * ring, up * ring, RingLine, RingOpen);
            }
            // The gate stays on the HUD, also if the correct angle is still outside of it.
            float shown = Mathf.Min(gateAngle, climb + ViewUp - 2f);
            if (!lines.PlaceOfDirection(DirectionAt(bearing, shown), out Vector3 gate)) return;
            // HUD-7: the launch text is above the gate.
            gate -= up * Mathf.Max(Vector3.Dot(gate - panel.TextPlaceOn(transform), up) + GateSpace * Unit, 0f);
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
        }

        private void DrawGlide()
        {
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
                DrawCircle(place, CircleRadius(place));
            }
            ref readonly DropComputer.Approach next = ref computer.Next;
            if (computer.Aims.Count == 0) DrawGlideToNose();
            if (computer.Reach <= 0f || !next.Valid) return;
            DrawScale(LaunchPanel.MaximumName, DropComputer.ShortestGlide);
            LoftPlan.LoftState loft = computer.Loft.State;
            bool holdsForLoft = inReach == 0 && next.OnCourse && !next.TooClose && loft != LoftPlan.LoftState.None && (loft != LoftPlan.LoftState.Waits || computer.CanLoft);
            if (holdsForLoft)
            {
                panel.Text(BombCues.Loft);
                DrawLoft(loft, BearingOf(next.Turn), Climb);
                return;
            }
            lastLoft = LoftPlan.LoftState.None;
            if (inReach > 0) panel.Text(BombCues.InRange);
            else if (next.TooClose) ShowNoRange();
            else if (!next.OnCourse)
            {
                if (lines.PlaceOfDirection(DirectionAt(BearingOf(next.Turn), Climb), out Vector3 top)) DrawThin(top - up * (MarkerSpace * Unit), top - up * ((MarkerSpace + HangingLine) * Unit), true);
                DrawSteer(next.Turn);
            }
            else if (!computer.CanLoft) ShowNoRange();
        }

        /// <summary>The same as for all other weapons.</summary>
        private void ShowNoRange()
        {
            panel.Text(LaunchCue.NoRange.Text);
            panel.Cross();
        }

        /// <summary>Without a selected target, the bomb glides to the place where the nose points.</summary>
        private void DrawGlideToNose()
        {
            if (!computer.NosePlace.HasValue)
            {
                panel.Text(LaunchCue.NoRange.Text);
                return;
            }
            Vector3 place = computer.NosePlace.Value.ToLocalPosition(), way = place - aircraft.transform.position;
            bool reached = computer.CanGlideTo(computer.NosePlace.Value);
            if (IsInView(way))
            {
                float radius = CircleRadius(place);
                DrawCircle(place, radius, dashed: !reached);
                if (reached) ShowArea(place, radius, rules.Type == BombType.Seeker);
            }
            way.y = 0f;
            panel.Draw(new LaunchPanel.Limit(LaunchPanel.MaximumName, computer.Reach), default, DropComputer.ShortestGlide, way.magnitude, way.magnitude);
            panel.Text(reached ? BombCues.InRange : LaunchCue.NoRange.Text);
        }

        /// <summary>BMB-29</summary>
        private void DrawEscape(BombGuidance bomb)
        {
            float way = bomb.DistanceTo(aircraft), safe = bomb.SafeDistance;
            warning = way < safe;
            Vector3 top = marker - up * (MarkerSpace * Unit), end = top - up * (HangingLine * Unit);
            DrawThin(top, end, false);
            if (warning) lines.Line(end, Vector3.Lerp(end, top, (safe - way) / safe), ThickLine);
            panel.Text(warning ? BombCues.TooClose : BombCues.Safe, warning);
            panel.Countdown(bomb.Seconds, warning);
        }

        // ---- Parts ----

        private void DrawThin(Vector3 from, Vector3 to, bool dashed)
        {
            if (dashed) lines.DashedLine(from, to, ThinLine, Dash, Gap);
            else lines.Line(from, to, ThinLine);
        }

        /// <summary>HUD-9: it comes down the line, and is at its end when the bomb becomes too low.</summary>
        private void DrawStaple(Vector3 top, Vector3 end)
        {
            if (computer.FuseMargin > StapleTime) return;
            Vector3 down = (end - top).normalized * Unit, side = new Vector3(-down.y, down.x, 0f) * StapleHalf;
            Vector3 place = Vector3.Lerp(end, top, computer.FuseMargin / StapleTime);
            lines.Line(place - side, place + side, StapleLine);
            lines.Line(place - side, place - side + down * StapleHook, StapleLine);
            lines.Line(place + side, place + side + down * StapleHook, StapleLine);
        }

        private void DrawCross(Vector3 center)
        {
            Vector3 one = new Vector3(CrossedSize, CrossedSize, 0f) * Unit, other = new Vector3(CrossedSize, -CrossedSize, 0f) * Unit;
            lines.Line(center - one, center + one, StapleLine);
            lines.Line(center - other, center + other, StapleLine);
        }

        /// <summary>The bomb does not look for units, so there is no circle. The line ends above the symbol of the target.</summary>
        private float DrawTarget()
        {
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
        /// <param name="crossed">The bomb does not explode.</param>
        private float DrawCircle(Vector3 place, float radius, bool dashed = false, bool crossed = false)
        {
            Vector3 way = place - aircraft.transform.position;
            float distance = Mathf.Max(way.magnitude, 1f);
            float width = Mathf.Clamp(radius / distance * SceneSingleton<PhysicalHUDRoot>.i.BaseCollimationDistance, SmallestCircle, LargestCircle) * Unit;
            float height = width * Mathf.Max(-way.y / distance, FlattestCircle);
            lines.Place(place, out Vector3 center);
            Vector3 right = new Vector3(up.y, -up.x, 0f);
            lines.Ellipse(center, right * width, up * height, CircleLine, dashed ? DashedCircle : 0f);
            if (crossed) DrawCross(center);
            else if (rules.Type != BombType.Unguided) lines.Diamond(center, DotSize);
            bottom = center - up * (height + CueSpace * Unit);
            return height;
        }

        /// <summary>For the symbols of the units: the groups divide near the circle, and the units that the bomb hits are filled.</summary>
        private void ShowArea(Vector3 place, float radius, bool choosesUnit)
        {
            Vector3 eye = aircraft.transform.position;
            float size = HideLabelsAt(place, radius);
            if (choosesUnit && rules.Type == BombType.Seeker && Time.timeSinceLevelLoad >= nextChoice)
            {
                nextChoice = Time.timeSinceLevelLoad + ChoiceInterval;
                TargetSearch.Selected(aircraft, selectedNow);
                nextUnit = BombGuidance.Choose(place.ToGlobalPosition(), radius, selectedNow, null, false, aircraft.NetworkHQ);
            }
            bool showsUnit = choosesUnit && rules.Type == BombType.Seeker;
            bool showsArea = rules.Type == BombType.Unguided || rules.Type == BombType.Submunitions || (rules.Type == BombType.Stored && rules.AltitudeFuse > 0f);
            SetArea(new SightArea(eye, place, Mathf.Max(size * NearFactor, SmallestNear), radius, !showsArea, showsUnit ? nextUnit : null));
        }

        /// <summary>The name of a unit must not cover the sight. Returns the size of the circle in degrees.</summary>
        private float HideLabelsAt(Vector3 place, float radius)
        {
            Vector3 way = place - aircraft.transform.position;
            float size = Mathf.Atan(radius / Mathf.Max(way.magnitude, 1f)) * Mathf.Rad2Deg;
            HideLabels(way, size + AngleOf(LabelSpace));
            return size;
        }

        /// <summary>The distance to the impact point is at the sight, because it is not a launch text (HUD-6).</summary>
        private void ShowDistance(float meters, Vector3 place)
        {
            if (PhysicalHUDRoot.CanUpdateText) distance.text = UnitConverter.DistanceReading(meters);
            distance.enabled = true;
            distance.transform.localPosition = place;
        }
    }
}
