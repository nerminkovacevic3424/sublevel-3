using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Turns the smooth blocks of a tunnel into broken rock: every face is cut into small squares and pushed about by
    /// a noise that only depends on the place in the world, so neighbouring blocks still meet. The colliders stay
    /// flat boxes, a little in front of the deepest hollows, so nothing can get stuck.
    /// </summary>
    internal static class RockMesher
    {
        private const float Step = 0.45f;

        internal static int Apply(string name, Material rock, Transform root)
        {
            string path = $"Assets/_Project/Generated/Rock_{name}.asset";
            MeshFilter[] blocks = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.GetComponent<MeshRenderer>()?.sharedMaterial == rock && f.GetComponent<BoxCollider>() != null).ToArray();
            AssetDatabase.DeleteAsset(path);
            var container = new Mesh { name = "Rock_" + name };
            AssetDatabase.CreateAsset(container, path);
            foreach (MeshFilter f in blocks)
            {
                Mesh m = Build(f.transform);
                m.name = "Rock_" + f.name;
                AssetDatabase.AddObjectToAsset(m, container);
                f.sharedMesh = m;
            }
            AssetDatabase.SaveAssets();
            return blocks.Length;
        }

        /// <summary>A broken lump about "size" metres across, each seed another. Stored with the tunnel's meshes.</summary>
        internal static GameObject Boulder(Transform parent, Material rock, Vector3 at, float size, int seed)
        {
            string path = $"Assets/_Project/Generated/P25_Boulder_{seed % 8}.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
                const int n = 9;
                Vector3 off = new Vector3(seed % 8 * 13.1f, seed % 8 * 7.7f, seed % 8 * 3.3f);
                foreach (Vector3 f in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    Vector3 a = f.y != 0f ? Vector3.right : Vector3.Cross(Vector3.up, f), b = Vector3.Cross(f, a);
                    int first = v.Count;
                    for (int j = 0; j <= n; j++)
                        for (int i = 0; i <= n; i++)
                        {
                            Vector3 c = f + a * (i * 2f / n - 1f) + b * (j * 2f / n - 1f), s = Vector3.Lerp(c * 0.62f, c.normalized, 0.6f);
                            Vector3 q = s * 1.6f + off;
                            float r = 1f + 0.38f * Noise(q.x, q.y, q.z);
                            v.Add(Vector3.Scale(s * r, new Vector3(0.52f, 0.42f, 0.48f)));
                            uv.Add(new Vector2(i / (float)n, j / (float)n) * 0.4f + new Vector2(off.x, off.y));
                            if (i == n || j == n) continue;
                            int k = first + j * (n + 1) + i;
                            tri.AddRange(new[] { k, k + 1, k + n + 2, k, k + n + 2, k + n + 1 });
                        }
                }
                m = new Mesh { name = "Boulder" + seed % 8, vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.ToArray() };
                m.RecalculateNormals();
                if (Vector3.Dot(m.normals[0], m.vertices[0]) < 0f)
                {
                    int[] q = m.triangles;
                    for (int i = 0; i < q.Length; i += 3) (q[i], q[i + 1]) = (q[i + 1], q[i]);
                    m.triangles = q;
                    m.RecalculateNormals();
                }
                m.RecalculateTangents();
                AssetDatabase.CreateAsset(m, path);
            }
            var go = new GameObject("Boulder", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(seed * 47f, seed * 101f, seed * 71f));
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = m;
            go.GetComponent<MeshRenderer>().sharedMaterial = rock;
            return go;
        }

        private static float Noise(float x, float y, float z) =>
            (Mathf.PerlinNoise(x + 31.7f, y + z * 0.71f + 11.3f) + Mathf.PerlinNoise(y - x * 0.37f + 57.1f, z + 83.9f)) - 1f;

        private static Vector3 Push(Vector3 p)
        {
            Vector3 a = p * 0.85f, b = p * 2.3f;
            var d = new Vector3(Noise(a.x, a.y, a.z) + 0.45f * Noise(b.x, b.y, b.z), 0f, Noise(a.z + 17f, a.y, a.x) + 0.45f * Noise(b.z + 17f, b.y, b.x));
            // Floors stay almost flat; roofs hang.
            d.y = p.y < 0.2f ? 0.1f * Noise(a.x, 3f, a.z) : (Noise(a.x + 7f, 5f, a.z) + 0.4f * Noise(b.x, 9f, b.z)) * Mathf.Clamp01((p.y - 0.5f) * 0.5f);
            return p + d * 0.27f;
        }

        private static Mesh Build(Transform t)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 size = t.lossyScale;
            foreach (Vector3 n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = n.y != 0f ? Vector3.right : Vector3.Cross(Vector3.up, n), b = Vector3.Cross(n, a);
                int na = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(Vector3.Dot(a, size)) / Step)), nb = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(Vector3.Dot(b, size)) / Step));
                int first = v.Count;
                for (int j = 0; j <= nb; j++)
                    for (int i = 0; i <= na; i++)
                    {
                        Vector3 local = n * 0.5f + a * (i / (float)na - 0.5f) + b * (j / (float)nb - 0.5f);
                        Vector3 world = t.TransformPoint(local);
                        v.Add(t.InverseTransformPoint(Push(world)));
                        uv.Add((n.y != 0f ? new Vector2(world.x, world.z) : new Vector2(n.x != 0f ? world.z : world.x, world.y)) * 0.32f);
                        if (i == na || j == nb) continue;
                        int k = first + j * (na + 1) + i;
                        tri.AddRange(new[] { k, k + 1, k + na + 2, k, k + na + 2, k + na + 1 });
                    }
            }
            var m = new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.ToArray() };
            m.RecalculateNormals();
            // Outside in? Then turn the triangles round.
            Vector3[] normals = m.normals;
            if (Vector3.Dot(normals[0], Vector3.right) < 0f)
            {
                int[] q = m.triangles;
                for (int i = 0; i < q.Length; i += 3) (q[i], q[i + 1]) = (q[i + 1], q[i]);
                m.triangles = q;
                m.RecalculateNormals();
            }
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
