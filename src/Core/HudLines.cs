using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using UnityEngine.Rendering;

namespace NOSim.Core
{
    /// <summary>
    /// Lines on the 3D HUD that move in each frame. All of them are in one mesh and have one color.
    /// Use: Begin, then the lines, then End. The points are relative to the parent, and the widths are in HUD units.
    /// </summary>
    public sealed class HudLines : MonoBehaviour
    {
        private const float ViewDistance = 1000f; // To change a direction to a point on the HUD
        private const int CircleCorners = 48;

        private static readonly AccessTools.FieldRef<PhysicalHUDRoot, GameObject> physicalBombingPrefab = AccessTools.FieldRefAccess<PhysicalHUDRoot, GameObject>(nameof(physicalBombingPrefab));
        private static readonly AccessTools.FieldRef<PhysicalHUDBombingState, MeshRenderer> ccipFallLine = AccessTools.FieldRefAccess<PhysicalHUDBombingState, MeshRenderer>(nameof(ccipFallLine));

        private readonly List<Vector3> points = new List<Vector3>(512);
        private readonly List<Vector2> middle = new List<Vector2>(512); // The material has a simple line in the middle of its image.
        private readonly List<int> triangles = new List<int>(2048);
        private MeshRenderer part;
        private Mesh mesh;
        private Transform frame;

        /// <summary>Returns null if the HUD is not ready.</summary>
        public static HudLines Create(string name, Transform parent)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            if (root == null) return null;
            MeshRenderer part = CreatePart(name, parent, out Mesh mesh);
            HudLines lines = part.gameObject.AddComponent<HudLines>();
            lines.frame = parent;
            lines.mesh = mesh;
            lines.mesh.MarkDynamic();
            lines.part = part;
            lines.part.enabled = false;
            return lines;
        }

        /// <summary>An empty part of the HUD with the material for lines. The HUD must be ready.</summary>
        public static MeshRenderer CreatePart(string name, Transform parent, out Mesh mesh)
        {
            // The bomb sight of the game has a simple material for lines.
            MeshRenderer style = ccipFallLine(physicalBombingPrefab(SceneSingleton<PhysicalHUDRoot>.i).GetComponent<PhysicalHUDBombingState>());
            GameObject holder = new GameObject(name) { layer = style.gameObject.layer };
            holder.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer part = holder.AddComponent<MeshRenderer>();
            part.sharedMaterials = style.sharedMaterials;
            part.shadowCastingMode = ShadowCastingMode.Off;
            part.receiveShadows = false;
            return part;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        /// <summary>One HUD unit is approximately 12 pixels on a 1080p screen.</summary>
        public static float Unit => SceneSingleton<PhysicalHUDRoot>.i.CzmRatio;

        /// <summary>The place on the HUD of an object in the world. Returns false if it is behind the pilot.</summary>
        public bool Place(Vector3 worldPosition, out Vector3 place)
        {
            Camera camera = SceneSingleton<CameraStateManager>.i.mainCamera;
            place = camera.WorldToCollimatedLocal(frame, worldPosition, out bool inFront, SceneSingleton<PhysicalHUDRoot>.i.CollimationDistance);
            return inFront;
        }

        public bool PlaceOfDirection(Vector3 direction, out Vector3 place) =>
            Place(SceneSingleton<CameraStateManager>.i.mainCamera.transform.position + direction.normalized * ViewDistance, out place);

        public void Begin()
        {
            points.Clear();
            middle.Clear();
            triangles.Clear();
        }

        public void Line(Vector3 from, Vector3 to, float width)
        {
            Vector3 way = to - from;
            if (way.sqrMagnitude < 1e-6f) return;
            Vector3 side = new Vector3(-way.y, way.x, 0f).normalized * (width * Unit / 2f);
            Quad(from - side, from + side, to + side, to - side);
        }

        public void DashedLine(Vector3 from, Vector3 to, float width, float dash, float gap)
        {
            float length = (to - from).magnitude / Unit;
            Vector3 step = (to - from).normalized * Unit;
            for (float at = 0f; at < length; at += dash + gap) Line(from + step * at, from + step * Mathf.Min(at + dash, length), width);
        }

        /// <param name="sideRadius">Half of the width, as a vector on the HUD.</param>
        /// <param name="upRadius">Half of the height, as a vector on the HUD.</param>
        /// <param name="open">The part of each corner that stays empty: 0 for a full line.</param>
        public void Ellipse(Vector3 center, Vector3 sideRadius, Vector3 upRadius, float width, float open = 0f)
        {
            const float step = 2f * Mathf.PI / CircleCorners;
            for (int i = 0; i < CircleCorners; i++)
            {
                if (open > 0f && i % 4 >= 4f * (1f - open)) continue;
                Line(OnEllipse(center, sideRadius, upRadius, i * step), OnEllipse(center, sideRadius, upRadius, (i + 1) * step), width);
            }
        }

        private static Vector3 OnEllipse(Vector3 center, Vector3 side, Vector3 up, float angle) => center + side * Mathf.Sin(angle) + up * Mathf.Cos(angle);

        public void Diamond(Vector3 center, float radius)
        {
            float size = radius * Unit;
            Quad(center + Vector3.up * size, center + Vector3.right * size, center + Vector3.down * size, center + Vector3.left * size);
        }

        /// <summary>Adds the two sides, because the material can show only one of them.</summary>
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = points.Count;
            points.Add(a);
            points.Add(b);
            points.Add(c);
            points.Add(d);
            for (int i = 0; i < 4; i++) middle.Add(new Vector2(0.5f, 0.5f));
            Triangle(first, 0, 1, 2);
            Triangle(first, 0, 2, 3);
            Triangle(first, 2, 1, 0);
            Triangle(first, 3, 2, 0);
        }

        private void Triangle(int first, int a, int b, int c)
        {
            triangles.Add(first + a);
            triangles.Add(first + b);
            triangles.Add(first + c);
        }

        public void End(Color color)
        {
            part.enabled = points.Count > 0;
            if (points.Count == 0) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, middle);
            mesh.SetTriangles(triangles, 0);
            part.SetColor(color);
        }

        public void Hide()
        {
            if (part != null) part.enabled = false;
        }
    }
}