using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Draws the game's flat white UI icons (tinted in the UI) without any image files:
    /// shapes are signed-distance functions in a 0..1 square, anti-aliased by their distance.
    /// Also renders weapon silhouettes straight from the view-model meshes (side view).
    /// Icons are written as PNG sprites under Textures/UI/Icons and reused if they exist,
    /// unless force is set.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IconPainter
    {
        public const string Dir = "Assets/_Project/Textures/UI/Icons";

        /// <summary>A shape: distance to its edge at point p (negative inside).</summary>
        public delegate float Sdf(Vector2 p);

        // ------------------------------------------------------------------ primitives

        public static Sdf Circle(float x, float y, float r) => p => (p - new Vector2(x, y)).magnitude - r;

        public static Sdf Box(float x, float y, float w, float h, float round = 0f) => p =>
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - x) - w * 0.5f + round, Mathf.Abs(p.y - y) - h * 0.5f + round);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        };

        public static Sdf Capsule(float ax, float ay, float bx, float by, float r) => p =>
        {
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by);
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        };

        /// <summary>Filled triangle.</summary>
        public static Sdf Tri(Vector2 a, Vector2 b, Vector2 c) => p =>
        {
            float Edge(Vector2 e0, Vector2 e1)
            {
                Vector2 e = e1 - e0, w = p - e0;
                Vector2 q = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                return q.magnitude;
            }
            float d = Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, c), Edge(c, a)));
            float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        };

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public static Sdf Union(params Sdf[] shapes) => p =>
        {
            float d = float.MaxValue;
            foreach (Sdf s in shapes) d = Mathf.Min(d, s(p));
            return d;
        };

        public static Sdf Cut(Sdf shape, params Sdf[] holes) => p =>
        {
            float d = shape(p);
            foreach (Sdf h in holes) d = Mathf.Max(d, -h(p));
            return d;
        };

        public static Sdf Ring(Sdf shape, float width) => p => Mathf.Abs(shape(p)) - width * 0.5f;

        // ------------------------------------------------------------------ the icon set

        public static readonly Dictionary<string, Func<Sdf>> Library = new Dictionary<string, Func<Sdf>>
        {
            ["Heart"] = () => Union(Circle(0.36f, 0.6f, 0.17f), Circle(0.64f, 0.6f, 0.17f),
                Tri(new Vector2(0.2f, 0.55f), new Vector2(0.8f, 0.55f), new Vector2(0.5f, 0.17f))),
            ["Eye"] = EyeShape,
            ["Battery"] = () => Union(Cut(Box(0.47f, 0.5f, 0.66f, 0.36f, 0.04f), Box(0.47f, 0.5f, 0.56f, 0.26f, 0.02f)),
                Box(0.86f, 0.5f, 0.07f, 0.16f, 0.02f), Box(0.3f, 0.5f, 0.14f, 0.2f), Box(0.47f, 0.5f, 0.14f, 0.2f)),
            ["Medkit"] = () => Union(Cut(Box(0.5f, 0.46f, 0.76f, 0.56f, 0.07f), Box(0.5f, 0.46f, 0.12f, 0.36f), Box(0.5f, 0.46f, 0.36f, 0.12f)),
                Ring(Box(0.5f, 0.78f, 0.28f, 0.14f, 0.04f), 0.05f)),
            ["Stamina"] = () => Union(Tri(new Vector2(0.55f, 0.92f), new Vector2(0.25f, 0.45f), new Vector2(0.52f, 0.47f)),
                Tri(new Vector2(0.45f, 0.08f), new Vector2(0.75f, 0.55f), new Vector2(0.48f, 0.53f))),
            ["AmmoPistol"] = () => Bullet(0.5f, 0.16f, 0.13f, 0.5f),
            ["AmmoShells"] = () => Union(Cut(Box(0.5f, 0.56f, 0.3f, 0.62f, 0.05f), Box(0.5f, 0.56f, 0.2f, 0.52f, 0.03f)),
                Box(0.5f, 0.17f, 0.34f, 0.14f, 0.02f), Box(0.5f, 0.6f, 0.08f, 0.38f)),
            ["AmmoMagnum"] = () => Bullet(0.5f, 0.08f, 0.15f, 0.62f),
            ["AmmoRifle"] = () => Union(Bullet(0.27f, 0.1f, 0.09f, 0.62f), Bullet(0.5f, 0.1f, 0.09f, 0.62f), Bullet(0.73f, 0.1f, 0.09f, 0.62f)),
            ["AmmoSmg"] = () => Union(Bullet(0.33f, 0.14f, 0.11f, 0.46f), Bullet(0.67f, 0.14f, 0.11f, 0.46f)),
            ["AmmoFlare"] = () => Union(Box(0.5f, 0.36f, 0.3f, 0.46f, 0.04f), Box(0.5f, 0.12f, 0.36f, 0.08f, 0.02f),
                Tri(new Vector2(0.36f, 0.62f), new Vector2(0.64f, 0.62f), new Vector2(0.5f, 0.94f)),
                Circle(0.5f, 0.68f, 0.1f)),
            ["Fuse"] = () => Union(Box(0.5f, 0.5f, 0.24f, 0.5f, 0.03f), Box(0.5f, 0.2f, 0.34f, 0.12f, 0.02f), Box(0.5f, 0.8f, 0.34f, 0.12f, 0.02f),
                Box(0.5f, 0.08f, 0.12f, 0.1f), Box(0.5f, 0.92f, 0.12f, 0.1f)),
            ["Note"] = () => Cut(Box(0.5f, 0.5f, 0.56f, 0.76f, 0.03f), Box(0.5f, 0.68f, 0.38f, 0.05f), Box(0.5f, 0.55f, 0.38f, 0.05f),
                Box(0.5f, 0.42f, 0.38f, 0.05f), Box(0.44f, 0.29f, 0.26f, 0.05f)),
            ["Key"] = () => Union(Ring(Circle(0.28f, 0.5f, 0.15f), 0.08f), Box(0.62f, 0.5f, 0.5f, 0.08f),
                Box(0.78f, 0.4f, 0.06f, 0.14f), Box(0.68f, 0.42f, 0.05f, 0.1f)),
            ["Keycard"] = () => Cut(Box(0.5f, 0.5f, 0.8f, 0.52f, 0.06f), Box(0.5f, 0.62f, 0.8f, 0.08f), Box(0.33f, 0.4f, 0.24f, 0.14f, 0.02f)),
            ["MapArrow"] = () => Cut(Tri(new Vector2(0.5f, 0.95f), new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.08f)),
                Tri(new Vector2(0.5f, 0.3f), new Vector2(0.1f, 0f), new Vector2(0.9f, 0f))),
            ["MapGoal"] = () => Union(Ring(Circle(0.5f, 0.5f, 0.38f), 0.1f), Circle(0.5f, 0.5f, 0.16f)),
            ["MapHide"] = () => Cut(Box(0.5f, 0.5f, 0.56f, 0.88f, 0.05f), Box(0.5f, 0.5f, 0.05f, 0.88f), Box(0.36f, 0.72f, 0.14f, 0.05f), Box(0.64f, 0.72f, 0.14f, 0.05f),
                Box(0.36f, 0.6f, 0.14f, 0.05f), Box(0.64f, 0.6f, 0.14f, 0.05f)),
            ["Weapon"] = () => Union(Box(0.55f, 0.6f, 0.7f, 0.14f, 0.02f), Box(0.32f, 0.38f, 0.14f, 0.32f, 0.02f)),
        };

        private static Sdf EyeShape()
        {
            Sdf lid = p =>
            {
                // Intersection of two circles = an almond.
                float a = (p - new Vector2(0.5f, 0.12f)).magnitude - 0.5f;
                float b = (p - new Vector2(0.5f, 0.88f)).magnitude - 0.5f;
                return Mathf.Max(a, b);
            };
            return Union(Ring(lid, 0.06f), Cut(Circle(0.5f, 0.5f, 0.14f), Circle(0.54f, 0.54f, 0.04f)));
        }

        private static Sdf Bullet(float x, float baseY, float width, float height)
        {
            float caseTop = baseY + height * 0.58f;
            return Union(Box(x, baseY + height * 0.29f, width, height * 0.58f, 0.01f),
                Box(x, baseY + 0.02f, width * 1.15f, 0.04f, 0.01f),
                Capsule(x, caseTop, x, baseY + height - width * 0.5f, width * 0.5f),
                Tri(new Vector2(x - width * 0.5f, caseTop + height * 0.1f), new Vector2(x + width * 0.5f, caseTop + height * 0.1f), new Vector2(x, baseY + height)));
        }

        // ------------------------------------------------------------------ writing

        /// <summary>Paints (or loads) a named icon from the library.</summary>
        public static Sprite Get(string name, int size = 96, bool force = false)
        {
            if (!Library.TryGetValue(name, out var make)) throw new ArgumentException("No icon " + name);
            string path = $"{Dir}/{name}.png";
            if (force || !File.Exists(path))
            {
                Sdf shape = make();
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float aa = 1.2f / size;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = shape(new Vector2((x + 0.5f) / size, (y + 0.5f) / size));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d / aa)));
                    }
                Write(tex, path);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// A side-view silhouette of a weapon model: every mesh under root (except hands, arms and
        /// muzzle effects) is projected onto the forward/up plane and filled, 4x supersampled.
        /// </summary>
        public static Sprite WeaponSilhouette(string name, Transform root, int width = 256, int height = 96)
        {
            const int ss = 4;
            int w = width * ss, h = height * ss;
            var tris = new List<Vector2>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || Skip(mf.transform, root)) continue;
                Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
                Vector3[] v = mf.sharedMesh.vertices;
                int[] t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(v[t[i]]);
                    tris.Add(new Vector2(p.z, p.y)); // forward -> right, up -> up
                }
            }
            if (tris.Count == 0) return null;

            Vector2 min = tris[0], max = tris[0];
            foreach (Vector2 p in tris) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Vector2 span = max - min;
            float scale = Mathf.Min((w * 0.92f) / Mathf.Max(span.x, 1e-4f), (h * 0.88f) / Mathf.Max(span.y, 1e-4f));
            Vector2 offset = new Vector2(w, h) * 0.5f - (min + span * 0.5f) * scale;

            var mask = new bool[w * h];
            for (int i = 0; i + 2 < tris.Count; i += 3)
                FillTriangle(mask, w, h, tris[i] * scale + offset, tris[i + 1] * scale + offset, tris[i + 2] * scale + offset);

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int count = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (mask[(y * ss + sy) * w + x * ss + sx]) count++;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, count / (float)(ss * ss)));
                }
            string path = $"{Dir}/Weapon_{name}.png";
            Write(tex, path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool Skip(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.StartsWith("Hand") || t.name.StartsWith("Arm") || t.name == "Muzzle") return true;
            return false;
        }

        private static void FillTriangle(bool[] mask, int w, int h, Vector2 a, Vector2 b, Vector2 c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float area = Cross(b - a, c - a);
            if (Mathf.Abs(area) < 1e-6f) return;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Cross(b - a, p - a) / area, w1 = Cross(c - b, p - b) / area, w2 = Cross(a - c, p - c) / area;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f) mask[y * w + x] = true;
                }
        }

        private static void Write(Texture2D tex, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }
}
