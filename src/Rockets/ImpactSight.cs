using System.Collections.Generic;
using HarmonyLib;
using NOSim.Core;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOSim.Rockets
{
    /// <summary>The impact sight on the 3D HUD (rockets.md, RKT-11 to RKT-14 and section 4).</summary>
    internal sealed class ImpactSight : MonoBehaviour
    {
        // HUD units at the base distance of the HUD. One unit is approximately 12 pixels on a 1080p screen.
        private const float Line = 0.12f, TickSpace = 0.35f, TickLength = 0.8f, SmallestTickStart = 0.8f, Dot = 0.1f, SmallestCircleWithDot = 0.5f;
        private const float TextSpace = 1.2f, LineSpace = 2f;
        private const int Corners = 48;
        private const string ObjectName = "NOSim impact sight", TextName = "NOSim impact distance";

        private static readonly AccessTools.FieldRef<PhysicalHUDRoot, GameObject> physicalBombingPrefab = AccessTools.FieldRefAccess<PhysicalHUDRoot, GameObject>(nameof(physicalBombingPrefab));
        private static readonly AccessTools.FieldRef<PhysicalHUDBombingState, MeshRenderer> ccipFallLine = AccessTools.FieldRefAccess<PhysicalHUDBombingState, MeshRenderer>(nameof(ccipFallLine));

        private readonly ImpactPoint impact = new ImpactPoint();
        private MeshRenderer sight;
        private TextMeshPro text;
        private Mesh mesh;
        private float radius = -1f;
        private TextMeshPro launchText;
        private Vector3 launchTextPlace;

        internal void Show(Aircraft aircraft, WeaponStation station, RocketRules rules, TextMeshPro hint, bool visible)
        {
            // We make the sight when the pilot selects the weapon, not in the dive.
            if (sight == null && !CreateSight(rules)) return;
            if (visible)
            {
                impact.Update(aircraft, station);
                visible = impact.Valid && Place(aircraft, rules);
            }
            sight.enabled = visible;
            text.enabled = visible;
            PlaceLaunchText(hint, visible);
        }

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

            float newRadius = RadiusOf(rules, root);
            if (!Mathf.Approximately(newRadius, radius)) Draw(newRadius);
            Color color = ThemeManager.Active.ColorTheme.AllClear;
            sight.transform.localPosition = place;
            sight.transform.localScale = Vector3.one * root.CzmRatio;
            sight.SetColor(color);
            text.transform.localPosition = place + Vector3.down * ((TickStart + TickLength + TextSpace) * root.CzmRatio);
            text.color = color;
            if (PhysicalHUDRoot.CanUpdateText) text.text = UnitConverter.DistanceReading(impact.Distance);
            return true;
        }

        private static float RadiusOf(RocketRules rules, PhysicalHUDRoot root) => Mathf.Tan(rules.CircleAngle) * root.BaseCollimationDistance;

        private bool CreateSight(RocketRules rules)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            if (root == null || ThemeManager.Active == null) return false;
            text = Hud.CreateText(TextName, transform, TextAlignmentOptions.Center);
            if (text == null) return false;

            // The bomb sight of the game has a simple material for lines.
            MeshRenderer line = ccipFallLine(physicalBombingPrefab(root).GetComponent<PhysicalHUDBombingState>());
            GameObject holder = new GameObject(ObjectName) { layer = line.gameObject.layer };
            holder.transform.SetParent(transform, false);
            mesh = new Mesh { name = ObjectName };
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            sight = holder.AddComponent<MeshRenderer>();
            sight.sharedMaterials = line.sharedMaterials;
            sight.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sight.receiveShadows = false;
            Draw(RadiusOf(rules, root));
            text.text = UnitConverter.DistanceReading(0f);
            text.ForceMeshUpdate();
            return true;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        // ---- Drawing ----

        /// <summary>The short lines start outside the circle, but not too near the center. Thus a small circle stays easy to see.</summary>
        private float TickStart => Mathf.Max(radius + TickSpace, SmallestTickStart);

        private void Draw(float newRadius)
        {
            radius = newRadius;
            List<Vector3> points = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int i = 0; i < Corners; i++)
            {
                Vector3 a = OnCircle(i), b = OnCircle(i + 1);
                AddQuad(points, triangles, a * (radius - Line / 2f), a * (radius + Line / 2f), b * (radius + Line / 2f), b * (radius - Line / 2f));
                if (radius >= SmallestCircleWithDot) AddQuad(points, triangles, Vector3.zero, a * Dot, b * Dot, Vector3.zero);
            }
            foreach (Vector3 direction in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right })
            {
                Vector3 side = new Vector3(direction.y, direction.x, 0f) * (Line / 2f);
                Vector3 start = direction * TickStart, end = direction * (TickStart + TickLength);
                AddQuad(points, triangles, start - side, start + side, end + side, end - side);
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, points.ConvertAll(point => new Vector2(0.5f, 0.5f)));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private static Vector3 OnCircle(int corner)
        {
            float angle = corner * 2f * Mathf.PI / Corners;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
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
