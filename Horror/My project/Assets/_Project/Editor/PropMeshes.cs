using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Shapes for the few pieces that have no good free model: ward curtains and morgue drawers.
    /// The drawer's front faces +z with its middle at the origin (1.08 wide, 0.66 high).
    /// </summary>
    internal static class PropMeshes
    {
        private const string Folder = "Assets/_Project/Art/Models/Generated/Props";

        internal static Mesh Curtain() => Get("Curtain", s =>
        {
            const int n = 90, rows = 6;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < rows; j++)
                    {
                        Vector3 P(int a, int b)
                        {
                            float z = (a / (float)n - 0.5f) * 1.92f, y = b / (float)rows * 1.62f;
                            float open = 0.035f + 0.02f * (1f - y / 1.62f); // folds spread towards the hem
                            return new Vector3(Mathf.Sin(z * 34f + Mathf.Sin(z * 5f) * 1.5f) * open + Mathf.Sin(z * 9f) * 0.012f, y, z);
                        }
                        if (side == 0) s.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j));
                        else s.Quad(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), P(i, j));
                    }
        }, true);

        internal static Mesh CurtainFrame() => Get("CurtainFrame", s =>
        {
            foreach (float z in new[] { -0.99f, 0.99f })
            {
                s.Tube(new Vector3(0f, 0.05f, z), new Vector3(0f, 1.84f, z), 0.014f);
                s.Tube(new Vector3(-0.24f, 0.05f, z), new Vector3(0.24f, 0.05f, z), 0.014f);
                foreach (float x in new[] { -0.24f, 0.24f }) s.Box(new Vector3(x, 0.03f, z), new Vector3(0.03f, 0.06f, 0.06f));
            }
            s.Tube(new Vector3(0f, 1.84f, -0.99f), new Vector3(0f, 1.84f, 0.99f), 0.014f);
        });

        internal static Mesh MorgueFront() => Get("MorgueFront", s =>
        {
            s.Box(new Vector3(0f, 0f, -0.02f), new Vector3(1.08f, 0.66f, 0.04f));
            s.Box(new Vector3(0f, 0f, 0.012f), new Vector3(0.98f, 0.56f, 0.03f));
            foreach (float y in new[] { -0.18f, 0.18f }) s.Box(new Vector3(-0.5f, y, 0.02f), new Vector3(0.05f, 0.1f, 0.05f)); // hinges
        });

        internal static Mesh MorgueSides() => Get("MorgueSides", s => s.Box(new Vector3(0f, 0f, -0.42f), new Vector3(1.08f, 0.66f, 0.76f)));

        internal static Mesh MorgueTray() => Get("MorgueTray", s =>
        {
            s.Box(new Vector3(0f, -0.24f, -0.75f), new Vector3(0.86f, 0.03f, 1.42f));
            foreach (float x in new[] { -0.44f, 0.44f }) s.Box(new Vector3(x, -0.2f, -0.75f), new Vector3(0.03f, 0.1f, 1.42f));
        });

        internal static Mesh MorgueHandle() => Get("MorgueHandle", s =>
        {
            s.Box(new Vector3(0.38f, 0f, 0.035f), new Vector3(0.07f, 0.2f, 0.03f));
            s.Tube(new Vector3(0.38f, 0.02f, 0.075f), new Vector3(0.2f, 0.02f, 0.085f), 0.013f);
            s.Tube(new Vector3(0.38f, 0.02f, 0.04f), new Vector3(0.38f, 0.02f, 0.08f), 0.018f);
        });

        internal static Mesh MorgueLabel() => Get("MorgueLabel", s => s.Box(new Vector3(-0.18f, 0.13f, 0.029f), new Vector3(0.2f, 0.1f, 0.006f)));

        // ---------------------------------------------------------------- a small mesh writer

        private sealed class Shape
        {
            public readonly List<Vector3> verts = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> tris = new List<int>();

            /// <summary>Corners clockwise as seen from the front.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = verts.Count;
                Vector3 n = Vector3.Cross(b - a, d - a);
                Vector2 U(Vector3 p) => Mathf.Abs(n.y) > Mathf.Abs(n.x) && Mathf.Abs(n.y) > Mathf.Abs(n.z) ? new Vector2(p.x, p.z)
                    : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
                foreach (Vector3 p in new[] { a, b, c, d }) { verts.Add(p); uv.Add(U(p)); }
                tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public void Box(Vector3 centre, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                foreach (Vector3 n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up, r = Vector3.Cross(u, n);
                    Vector3 c = centre + Vector3.Scale(n, h), a = Vector3.Scale(u, h), b = Vector3.Scale(r, h);
                    Vector3 p0 = c - a - b, p1 = c + a - b, p2 = c + a + b, p3 = c - a + b;
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p3 - p0), n) > 0f) Quad(p0, p1, p2, p3); else Quad(p3, p2, p1, p0);
                }
            }

            public void Tube(Vector3 from, Vector3 to, float radius)
            {
                Vector3 axis = (to - from).normalized, u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, w = Vector3.Cross(axis, u);
                const int n = 10;
                for (int i = 0; i < n; i++)
                {
                    Vector3 A(int k) => (u * Mathf.Cos(k * Mathf.PI * 2f / n) + w * Mathf.Sin(k * Mathf.PI * 2f / n)) * radius;
                    Vector3 a = from + A(i), b = to + A(i), c = to + A(i + 1), d = from + A(i + 1);
                    if (Vector3.Dot(Vector3.Cross(b - a, d - a), A(i) + A(i + 1)) > 0f) Quad(a, b, c, d); else Quad(d, c, b, a);
                }
            }
        }

        private static Mesh Get(string name, System.Action<Shape> draw, bool smooth = false)
        {
            string path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            System.IO.Directory.CreateDirectory(Folder);
            var s = new Shape();
            draw(s);
            mesh = new Mesh { name = name };
            mesh.SetVertices(s.verts);
            mesh.SetUVs(0, s.uv);
            mesh.SetTriangles(s.tris, 0);
            mesh.RecalculateNormals();
            if (smooth) Smooth(mesh);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Same place and roughly the same direction: one normal, so folds look round.</summary>
        private static void Smooth(Mesh mesh)
        {
            Vector3[] v = mesh.vertices, n = mesh.normals;
            var sum = new Dictionary<(int, int, int, bool), Vector3>();
            (int, int, int, bool) Key(int i) => (Mathf.RoundToInt(v[i].x * 2000f), Mathf.RoundToInt(v[i].y * 2000f), Mathf.RoundToInt(v[i].z * 2000f), n[i].x > 0f);
            for (int i = 0; i < v.Length; i++) { sum.TryGetValue(Key(i), out Vector3 s); sum[Key(i)] = s + n[i]; }
            var smooth = new Vector3[n.Length];
            for (int i = 0; i < v.Length; i++) smooth[i] = sum[Key(i)].normalized;
            mesh.normals = smooth;
        }
    }
}
