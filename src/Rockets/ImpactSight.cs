using System.Collections.Generic;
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
    internal sealed class ImpactSight : MonoBehaviour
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
        private const int Corners = 64, ArcParts = 128, IndicesOfQuad = 12;
        private const string ObjectName = "NOSim impact sight", RingName = "NOSim impact sight ring", TextName = "NOSim impact distance";

        private static readonly AccessTools.FieldRef<PhysicalHUDRoot, GameObject> physicalBombingPrefab = AccessTools.FieldRefAccess<PhysicalHUDRoot, GameObject>(nameof(physicalBombingPrefab));
        private static readonly AccessTools.FieldRef<PhysicalHUDBombingState, MeshRenderer> ccipFallLine = AccessTools.FieldRefAccess<PhysicalHUDBombingState, MeshRenderer>(nameof(ccipFallLine));

        // The sight that the player sees now
        private static int lastFrame = -1000;
        private static bool lastVisible, lastNear;
        private static LaunchCue lastReason = LaunchCue.None; // Why there is no sight
        private static SightArea lastArea, lastLabelArea;

        private readonly ImpactPoint impact = new ImpactPoint();
        private MeshRenderer sight, ring;
        private TextMeshPro text;
        private Mesh sightMesh, ringMesh;
        private Shape shape; // The last drawing
        private int fixedIndices, arcParts; // The arc is the last part of the mesh. We show only the first parts of it.
        private TextMeshPro launchText;
        private Vector3 launchTextPlace;

        /// <summary>The sizes that the drawing depends on.</summary>
        private struct Shape
        {
            internal float Circle, Ring, Far, Near;

            internal bool IsSame(in Shape other) => Circle == other.Circle && Ring == other.Ring && Far == other.Far && Near == other.Near;
        }

        private static bool IsCurrent => Time.frameCount - lastFrame <= 1;

        /// <summary>The sight replaces the launch text. Without a sight, the text gives the reason (RKT-14).</summary>
        internal static LaunchCue Cue => IsCurrent ? lastReason : LaunchCue.None;

        /// <summary>RKT-23: the units near the sight have separate symbols only while the arc is not full.</summary>
        internal static SightArea? Area => IsCurrent && lastVisible && lastNear ? lastArea : (SightArea?)null;

        /// <summary>The label of a target at this position covers the sight.</summary>
        internal static bool IsUnderLabel(Vector3 position) => IsCurrent && lastVisible && lastLabelArea.IsInImpactArea(position);

        internal void Show(Aircraft aircraft, WeaponStation station, RocketRules rules, TextMeshPro hint, bool visible)
        {
            // We make the sight when the pilot selects the weapon, not in the dive.
            if (sight == null && !CreateSight(rules)) return;
            lastReason = LaunchCue.None;
            if (visible)
            {
                impact.Update(aircraft, station);
                if (impact.TooFar) lastReason = LaunchCue.OutOfRange;
                else if (impact.Valid && Vector3.Angle(impact.DirectionFrom(aircraft), aircraft.transform.forward) > LargestAngle) lastReason = LaunchCue.OutOfArc;
                visible = impact.Valid && lastReason == LaunchCue.None && Place(aircraft, rules);
            }
            sight.enabled = ring.enabled = text.enabled = visible;
            PlaceLaunchText(hint, visible);

            lastFrame = Time.frameCount;
            lastVisible = visible;
            if (!visible) return;
            lastNear = impact.Distance < RocketsPlugin.SightFull.Value * Units.MetersPerKilometer * (lastNear ? NearHysteresis : 1f);
            Vector3 eye = aircraft.transform.position, direction = impact.DirectionFrom(aircraft);
            lastArea = new SightArea(eye, direction, AngleOf(shape.Ring * NearSize), rules.CircleAngle * Mathf.Rad2Deg);
            lastLabelArea = new SightArea(eye, direction, 0f, AngleOf(shape.Ring + LabelSpace));
        }

        /// <summary>The angle of a distance on the HUD, in degrees.</summary>
        private static float AngleOf(float hudUnits) => Mathf.Atan(hudUnits / SceneSingleton<PhysicalHUDRoot>.i.BaseCollimationDistance) * Mathf.Rad2Deg;

        /// <summary>The launch text is below the sight, where the pilot looks. Without a sight, it is at the place of the original game.</summary>
        private void PlaceLaunchText(TextMeshPro hint, bool belowSight)
        {
            if (launchText != hint)
            {
                launchText = hint;
                launchTextPlace = hint.transform.localPosition;
            }
            if (belowSight) hint.transform.position = text.transform.position - text.transform.up * (LineSpace * SceneSingleton<PhysicalHUDRoot>.i.CzmRatio);
            else hint.transform.localPosition = launchTextPlace;
        }

        private bool Place(Aircraft aircraft, RocketRules rules)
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

        private bool CreateSight(RocketRules rules)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            if (root == null || ThemeManager.Active == null) return false;
            text = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            if (text == null) return false;

            // The bomb sight of the game has a simple material for lines.
            MeshRenderer line = ccipFallLine(physicalBombingPrefab(root).GetComponent<PhysicalHUDBombingState>());
            ring = CreatePart(RingName, line, out ringMesh);
            sight = CreatePart(ObjectName, line, out sightMesh);
            Draw(ShapeOf(rules, root));
            ShowArc(0f); // The first change is slow.
            text.text = UnitConverter.DistanceReading(0f);
            text.ForceMeshUpdate();
            return true;
        }

        private MeshRenderer CreatePart(string partName, MeshRenderer style, out Mesh mesh)
        {
            GameObject holder = new GameObject(partName) { layer = style.gameObject.layer };
            holder.transform.SetParent(transform, false);
            mesh = new Mesh { name = partName };
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer part = holder.AddComponent<MeshRenderer>();
            part.sharedMaterials = style.sharedMaterials;
            part.shadowCastingMode = ShadowCastingMode.Off;
            part.receiveShadows = false;
            return part;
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
            List<Vector3> points = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int i = 0; i < Corners; i++) AddArcPart(points, triangles, i, Corners, shape.Ring, ThinLine);
            Fill(ringMesh, points, triangles);

            points.Clear();
            triangles.Clear();
            for (int i = 0; i < Corners; i++)
            {
                AddArcPart(points, triangles, i, Corners, shape.Circle, Line); // RKT-12
            }
            float crossStart = Mathf.Max(shape.Circle, SmallestCrossStart);
            for (int i = 0; i < CrossLines; i++) AddLine(points, triangles, (float)i / CrossLines, crossStart, shape.Ring);
            AddLine(points, triangles, shape.Far, shape.Ring, shape.Ring + MarkLength);
            AddLine(points, triangles, shape.Near, shape.Ring, shape.Ring + MarkLength);
            fixedIndices = triangles.Count;
            for (int i = 0; i < ArcParts; i++) AddArcPart(points, triangles, i, ArcParts, shape.Ring, ArcLine);
            Fill(sightMesh, points, triangles);
            arcParts = ArcParts;
        }

        private static void Fill(Mesh mesh, List<Vector3> points, List<int> triangles)
        {
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, points.ConvertAll(point => new Vector2(0.5f, 0.5f)));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>RKT-22. It only changes the number of parts that the HUD shows, so it is not necessary to draw again.</summary>
        private void ShowArc(float distance)
        {
            int parts = Mathf.RoundToInt(PartOfArc(distance / Units.MetersPerKilometer) * ArcParts);
            if (parts == arcParts) return;
            arcParts = parts;
            SubMeshDescriptor part = new SubMeshDescriptor(0, fixedIndices + parts * IndicesOfQuad) { bounds = sightMesh.bounds, vertexCount = sightMesh.vertexCount };
            sightMesh.SetSubMesh(0, part, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        /// <summary>The first corner is at the top, and the next ones follow the direction of a clock.</summary>
        private static Vector3 OnCircle(float corner, int corners)
        {
            float angle = corner * 2f * Mathf.PI / corners;
            return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
        }

        private static void AddArcPart(List<Vector3> points, List<int> triangles, int corner, int corners, float radius, float line)
        {
            Vector3 a = OnCircle(corner, corners), b = OnCircle(corner + 1, corners);
            float inside = radius - line / 2f, outside = radius + line / 2f;
            AddQuad(points, triangles, a * inside, a * outside, b * outside, b * inside);
        }

        /// <summary>A line from the center to the outside, between two distances from the center.</summary>
        private static void AddLine(List<Vector3> points, List<int> triangles, float partOfArc, float from, float to)
        {
            Vector3 direction = OnCircle(partOfArc, 1);
            Vector3 side = new Vector3(direction.y, -direction.x, 0f) * (Line / 2f);
            Vector3 start = direction * from, end = direction * to;
            AddQuad(points, triangles, start - side, start + side, end + side, end - side);
        }

        /// <summary>Adds the two sides, because the material can show only one of them.</summary>
        private static void AddQuad(List<Vector3> points, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = points.Count;
            points.AddRange(new[] { a, b, c, d });
            foreach (int corner in new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 }) triangles.Add(first + corner);
        }
    }
    [HarmonyPatch(typeof(PhysicalHUDLaserGuidedState), nameof(PhysicalHUDLaserGuidedState.UpdateWeaponDisplay))]
    [HarmonyPriority(Priority.Low)] // Core shows its text first, and we copy the style of that text.
    internal static class ShowImpactSight
    {
        private static void Postfix(PhysicalHUDLaserGuidedState __instance, Aircraft aircraft, List<Unit> targetList, WeaponStation ___weaponStation, TextMeshPro ___hint,
            MeshRenderer ___outerCircle, MeshRenderer ___innerCircle, TextMeshPro ___maxRangeText)
        {
            if (!(Weapons.Get(___weaponStation) is RocketRules rules) || !GameManager.IsLocalAircraft(aircraft)) return;
            if (!__instance.TryGetComponent(out ImpactSight sight)) sight = __instance.gameObject.AddComponent<ImpactSight>();
            bool unguided = !rules.Guided || targetList.Count == 0;
            sight.Show(aircraft, ___weaponStation, rules, ___hint, unguided && ___weaponStation.Ammo > 0 && !aircraft.gearDeployed); // RKT-13
            // The circle and the range of the game are for a guided launch.
            if (!rules.Guided) ___outerCircle.enabled = ___innerCircle.enabled = ___maxRangeText.enabled = false;
        }
    }
}
