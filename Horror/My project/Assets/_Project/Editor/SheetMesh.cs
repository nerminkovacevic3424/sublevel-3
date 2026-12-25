using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>A sheet lying over a body on its back: head at -x, feet at +x, the table top at y = 0.</summary>
    internal static class SheetMesh
    {
        private const string Path = "Assets/_Project/Materials/SheetMesh.asset";
        private const float Length = 2f, Width = 0.8f;
        private const int Along = 96, Across = 44;

        internal static Mesh Get()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
            if (mesh != null) return mesh;
            var points = new Vector3[(Along + 1) * (Across + 1)];
            var uv = new Vector2[points.Length];
            var tris = new int[Along * Across * 6];
            int t = 0;
            for (int i = 0; i <= Along; i++)
                for (int j = 0; j <= Across; j++)
                {
                    float x = (i / (float)Along - 0.5f) * Length, z = (j / (float)Across - 0.5f) * Width;
                    int k = i * (Across + 1) + j;
                    points[k] = new Vector3(x, Height(x, z), z);
                    uv[k] = new Vector2(x, z);
                    if (i == Along || j == Across) continue;
                    int up = k + Across + 1;
                    tris[t++] = k; tris[t++] = k + 1; tris[t++] = up;
                    tris[t++] = up; tris[t++] = k + 1; tris[t++] = up + 1;
                }
            mesh = new Mesh { name = "SheetMesh", vertices = points, uv = uv, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Path);
            return mesh;
        }

        private static float Height(float x, float z)
        {
            float h = Bump(x, z, -0.78f, 0f, 0.13f, 0.11f, 0.23f);          // head
            h = Soft(h, Bump(x, z, -0.36f, 0f, 0.34f, 0.24f, 0.23f));       // chest
            h = Soft(h, Bump(x, z, 0.02f, 0f, 0.26f, 0.2f, 0.18f));         // hips
            foreach (float side in new[] { -0.1f, 0.1f })
            {
                h = Soft(h, Bump(x, z, 0.4f, side, 0.42f, 0.1f, 0.13f));    // leg
                h = Soft(h, Bump(x, z, 0.84f, side * 1.1f, 0.08f, 0.07f, 0.23f)); // foot
                h = Soft(h, Bump(x, z, -0.12f, side * 2.7f, 0.4f, 0.07f, 0.1f));  // arm
            }
            float folds = (Mathf.PerlinNoise(x * 5f + 20f, z * 16f + 5f) - 0.5f) * 0.03f;
            return Mathf.Max(0.006f, h + folds * Mathf.Clamp01(h * 12f + 0.25f));
        }

        private static float Bump(float x, float z, float cx, float cz, float rx, float rz, float height)
        {
            float d = (x - cx) * (x - cx) / (rx * rx) + (z - cz) * (z - cz) / (rz * rz);
            return height * Mathf.Exp(-d * d * 0.55f);
        }

        /// <summary>The higher of the two, with the cloth hanging a little between them.</summary>
        private static float Soft(float a, float b)
        {
            const float k = 0.05f;
            float m = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Max(a, b) + m * m * k * 0.25f;
        }
    }
}
