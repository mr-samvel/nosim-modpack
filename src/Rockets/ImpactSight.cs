using HarmonyLib;
using NOSim.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace NOSim.Rockets
{
    /// <summary>The impact sight on the 3D HUD (rockets.md, RKT-11 to RKT-14, RKT-22 and section 4).</summary>
    internal sealed class ImpactSight : WeaponSight
    {
        // HUD units at the base distance of the HUD. One unit is approximately 12 pixels on a 1080p screen.
        private const float SmallestRing = 1.75f, RingSpace = 0.7f, ThinLine = 0.09f, Line = 0.13f, ArcLine = 0.28f;
        private const float MarkLength = 0.75f; // The two lines outside the ring
        private const float SmallestCrossStart = 0.97f; // The lines of the cross are between the two circles, but not longer than for the AGR-18.
        private const int CrossLines = 4;
        private const float NearSize = 2.5f, NearHysteresis = 1.05f; // RKT-23. The size is in radii of the ring.
        private const float TextSpace = 1.5f, LineSpace = 2f;
        private const float LabelSpace = 2.6f; // The label of a target is above and below it. Thus it can cover the sight from outside the ring.
        private const float RingAlpha = 0.45f;
        private const float LargestAngle = 20f; // Degrees from the nose. Farther away, the sight is not on the HUD.
        private const int Corners = 64, ArcParts = 128;
        private const string ObjectName = "NOSim impact sight", RingName = "NOSim impact sight ring", TextName = "NOSim impact distance";

        private static readonly AccessTools.FieldRef<PhysicalHUDLaserGuidedState, TextMeshPro> hint = AccessTools.FieldRefAccess<PhysicalHUDLaserGuidedState, TextMeshPro>(nameof(hint));
        private static readonly AccessTools.FieldRef<PhysicalHUDLaserGuidedState, TextMeshPro> maxRangeText = AccessTools.FieldRefAccess<PhysicalHUDLaserGuidedState, TextMeshPro>(nameof(maxRangeText));
        private static readonly AccessTools.FieldRef<PhysicalHUDLaserGuidedState, MeshRenderer> outerCircle = AccessTools.FieldRefAccess<PhysicalHUDLaserGuidedState, MeshRenderer>(nameof(outerCircle));
        private static readonly AccessTools.FieldRef<PhysicalHUDLaserGuidedState, MeshRenderer> innerCircle = AccessTools.FieldRefAccess<PhysicalHUDLaserGuidedState, MeshRenderer>(nameof(innerCircle));

        private readonly LineMesh drawing = new LineMesh();
        private PhysicalHUDLaserGuidedState hudPart;
        private bool isNear;
        private LaunchCue reason = LaunchCue.None; // Why there is no sight

        private readonly ImpactPoint impact = new ImpactPoint();
        private MeshRenderer sight, ring;
        private TextMeshPro text;
        private Mesh sightMesh, ringMesh;
        private Shape shape; // The last drawing
        private int fixedIndices, arcParts; // The arc is the last part of the mesh. We show only the first parts of it.
        private Vector3 launchTextPlace;

        /// <summary>The sizes that the drawing depends on.</summary>
        private struct Shape
        {
            internal float Circle, Ring, Far, Near;

            internal bool IsSame(in Shape other) => Circle == other.Circle && Ring == other.Ring && Far == other.Far && Near == other.Near;
        }

        /// <summary>The sight replaces the launch text. Without a sight, the text gives the reason (RKT-14).</summary>
        public override LaunchCue Cue => reason;

        protected override void DrawSight(WeaponRules weaponRules)
        {
            RocketRules rules = (RocketRules)weaponRules;
            bool unguided = !rules.Guided || TargetSearch.Newest(aircraft) == null;
            bool visible = unguided && station.Ammo > 0 && !aircraft.gearDeployed; // RKT-13
            reason = LaunchCue.None;
            if (visible)
            {
                impact.Update(aircraft, station);
                if (impact.TooFar) reason = LaunchCue.OutOfRange;
                else if (impact.Valid && Vector3.Angle(impact.DirectionFrom(aircraft), aircraft.transform.forward) > LargestAngle) reason = LaunchCue.OutOfArc;
                visible = impact.Valid && reason == LaunchCue.None && Place(rules);
            }
            sight.enabled = ring.enabled = text.enabled = visible;
            PlaceLaunchText(visible);
            // The circle and the range of the game are for a guided launch.
            if (!rules.Guided) outerCircle(hudPart).enabled = innerCircle(hudPart).enabled = maxRangeText(hudPart).enabled = false;
            if (!visible) return;

            Vector3 direction = impact.DirectionFrom(aircraft);
            HideLabels(direction, AngleOf(shape.Ring + LabelSpace));
            isNear = impact.Distance < RocketsPlugin.SightFull.Value * Units.MetersPerKilometer * (isNear ? NearHysteresis : 1f);
            // RKT-23: the units near the sight have separate symbols only while the arc is not full.
            if (isNear) SetArea(new SightArea(aircraft.transform.position, direction, AngleOf(shape.Ring * NearSize), rules.CircleAngle * Mathf.Rad2Deg));
        }

        /// <summary>The launch text is below the sight, where the pilot looks. Without a sight, it is at the place of the original game.</summary>
        private void PlaceLaunchText(bool belowSight)
        {
            TextMeshPro cue = hint(hudPart);
            if (belowSight) cue.transform.position = text.transform.position - text.transform.up * (LineSpace * SceneSingleton<PhysicalHUDRoot>.i.CzmRatio);
            else cue.transform.localPosition = launchTextPlace;
        }

        private bool Place(RocketRules rules)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            Camera camera = SceneSingleton<CameraStateManager>.i.mainCamera;
            Vector3 place = camera.WorldToCollimatedLocal(transform, impact.PositionFrom(aircraft), out bool inFront, root.CollimationDistance);
            if (!inFront) return false;

            Shape now = ShapeOf(rules, root);
            if (!now.IsSame(shape)) Draw(now);
            ShowArc(impact.Distance);
            Color color = ThemeManager.Active.ColorTheme.AllClear;
            sight.transform.localPosition = ring.transform.localPosition = place;
            sight.transform.localScale = ring.transform.localScale = Vector3.one * root.CzmRatio;
            sight.SetColor(color);
            ring.SetColor(color.WithAlpha(RingAlpha));
            text.transform.localPosition = place + Vector3.down * ((shape.Ring + TextSpace) * root.CzmRatio);
            text.color = color;
            if (PhysicalHUDRoot.CanUpdateText) text.text = UnitConverter.DistanceReading(impact.Distance);
            return true;
        }

        private static Shape ShapeOf(RocketRules rules, PhysicalHUDRoot root)
        {
            float circle = Mathf.Tan(rules.CircleAngle) * root.BaseCollimationDistance;
            return new Shape
            {
                Circle = circle,
                Ring = Mathf.Max(SmallestRing, circle + RingSpace),
                Far = PartOfArc(RocketsPlugin.SightFar.Value),
                Near = PartOfArc(RocketsPlugin.SightNear.Value)
            };
        }

        private static float PartOfArc(float kilometers) => Mathf.Clamp01(kilometers / Mathf.Max(RocketsPlugin.SightFull.Value, 0.1f));

        protected override bool Create(WeaponRules weaponRules)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            if (root == null || ThemeManager.Active == null) return false;
            text = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            if (text == null) return false;

            ring = HudLines.CreatePart(RingName, transform, out ringMesh);
            sight = HudLines.CreatePart(ObjectName, transform, out sightMesh);
            hudPart = GetComponent<PhysicalHUDLaserGuidedState>();
            launchTextPlace = hint(hudPart).transform.localPosition;
            Draw(ShapeOf((RocketRules)weaponRules, root));
            ShowArc(0f); // The first change is slow.
            text.text = UnitConverter.DistanceReading(0f);
            text.ForceMeshUpdate();
            return true;
        }

        private void OnDestroy()
        {
            if (sightMesh != null) Destroy(sightMesh);
            if (ringMesh != null) Destroy(ringMesh);
        }

        // ---- Drawing ----

        private void Draw(in Shape now)
        {
            shape = now;
            drawing.Clear();
            for (int i = 0; i < Corners; i++) AddArcPart(i, Corners, shape.Ring, ThinLine);
            drawing.Fill(ringMesh);

            drawing.Clear();
            for (int i = 0; i < Corners; i++) AddArcPart(i, Corners, shape.Circle, Line); // RKT-12
            float crossStart = Mathf.Max(shape.Circle, SmallestCrossStart);
            for (int i = 0; i < CrossLines; i++) AddLine((float)i / CrossLines, crossStart, shape.Ring);
            AddLine(shape.Far, shape.Ring, shape.Ring + MarkLength);
            AddLine(shape.Near, shape.Ring, shape.Ring + MarkLength);
            fixedIndices = drawing.IndexCount;
            for (int i = 0; i < ArcParts; i++) AddArcPart(i, ArcParts, shape.Ring, ArcLine);
            drawing.Fill(sightMesh);
            arcParts = ArcParts;
        }

        /// <summary>RKT-22. It only changes the number of parts that the HUD shows, so it is not necessary to draw again.</summary>
        private void ShowArc(float distance)
        {
            int parts = Mathf.RoundToInt(PartOfArc(distance / Units.MetersPerKilometer) * ArcParts);
            if (parts == arcParts) return;
            arcParts = parts;
            SubMeshDescriptor part = new SubMeshDescriptor(0, fixedIndices + parts * LineMesh.IndicesOfQuad) { bounds = sightMesh.bounds, vertexCount = sightMesh.vertexCount };
            sightMesh.SetSubMesh(0, part, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        /// <summary>The first corner is at the top, and the next ones follow the direction of a clock.</summary>
        private static Vector3 OnCircle(float corner, int corners)
        {
            float angle = corner * 2f * Mathf.PI / corners;
            return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
        }

        private void AddArcPart(int corner, int corners, float radius, float line)
        {
            Vector3 a = OnCircle(corner, corners), b = OnCircle(corner + 1, corners);
            float inside = radius - line / 2f, outside = radius + line / 2f;
            drawing.Quad(a * inside, a * outside, b * outside, b * inside);
        }

        /// <summary>A line from the center to the outside, between two distances from the center.</summary>
        private void AddLine(float partOfArc, float from, float to)
        {
            Vector3 direction = OnCircle(partOfArc, 1);
            drawing.Line(direction * from, direction * to, Line);
        }
    }
}
