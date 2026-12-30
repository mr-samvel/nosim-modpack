using System.Collections.Generic;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Collects lines and areas, and makes one mesh from them.</summary>
    public sealed class LineMesh
    {
        /// <summary>The indices in the mesh for one line or one area.</summary>
        public const int IndicesOfQuad = 12;
        private const float Shortest = 0.001f;

        private readonly List<Vector3> points = new List<Vector3>(512);
        private readonly List<Vector2> middle = new List<Vector2>(512); // The material has a simple line in the middle of its image.
        private readonly List<int> triangles = new List<int>(2048);

        public bool IsEmpty => points.Count == 0;
        public int IndexCount => triangles.Count;

        public void Clear()
        {
            points.Clear();
            middle.Clear();
            triangles.Clear();
        }

        public void Line(Vector3 from, Vector3 to, float width)
        {
            Vector3 way = to - from;
            if (way.sqrMagnitude < Shortest * Shortest) return;
            Vector3 side = new Vector3(-way.y, way.x, 0f).normalized * (width / 2f);
            Quad(from - side, from + side, to + side, to - side);
        }

        /// <summary>Adds the two sides, because the material can show only one of them.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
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

        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, middle);
            mesh.SetTriangles(triangles, 0);
        }
    }
}
