using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Turns the CC0 texture sets in Textures/CC0/&lt;Id&gt;/ (ambientCG naming: _Color, _NormalGL,
    /// _Roughness, _Metalness, _AmbientOcclusion, _Opacity) into URP Lit materials in
    /// Materials/HD. Roughness (+ metalness) is packed into the metallic/smoothness map URP
    /// expects; import settings (normal map, linear data maps, anisotropic filtering) are set.
    /// Tiling is per metre, for meshes made by BoxUvMesher.
    /// </summary>
    public static class MaterialLibrary
    {
        private const string TextureRoot = "Assets/_Project/Textures/CC0";
        private const string MaterialDir = "Assets/_Project/Materials/HD";

        /// <summary>One material definition.</summary>
        public struct Spec
        {
            public string name;       // material file name, e.g. "M_ConcreteWall"
            public string textureId;  // folder in Textures/CC0
            public float tileMeters;  // one texture repeat every N metres
            public Color tint;
            public float smoothness;  // multiplier on the texture's smoothness
            public float normalStrength;
        }

        public static Spec Make(string name, string id, float tile, Color tint, float smoothness = 1f, float normal = 1f) =>
            new Spec { name = name, textureId = id, tileMeters = tile, tint = tint, smoothness = smoothness, normalStrength = normal };

        /// <summary>Creates or refreshes the material. Returns null if its textures are missing.</summary>
        public static Material Build(Spec spec)
        {
            string dir = TextureRoot + "/" + spec.textureId;
            string color = Find(dir, spec.textureId, "Color");
            if (color == null)
            {
                Debug.LogWarning($"[Materials] No textures for {spec.textureId} in {dir}.");
                return null;
            }
            string normal = Find(dir, spec.textureId, "NormalGL");
            string rough = Find(dir, spec.textureId, "Roughness");
            string metal = Find(dir, spec.textureId, "Metalness");
            string ao = Find(dir, spec.textureId, "AmbientOcclusion");
            string opacity = Find(dir, spec.textureId, "Opacity");

            string albedo = opacity != null ? PackAlbedoAlpha(dir, spec.textureId, color, opacity) : color;
            string metallicSmooth = rough != null ? PackMetallicSmoothness(dir, spec.textureId, rough, metal) : null;

            Configure(albedo, srgb: true, normalMap: false, alpha: opacity != null);
            if (normal != null) Configure(normal, srgb: false, normalMap: true, alpha: false);
            if (metallicSmooth != null) Configure(metallicSmooth, srgb: false, normalMap: false, alpha: true);
            if (ao != null) Configure(ao, srgb: false, normalMap: false, alpha: false);

            EnsureFolder(MaterialDir);
            string path = MaterialDir + "/" + spec.name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }

            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            m.SetColor("_BaseColor", spec.tint);
            Vector2 tiling = Vector2.one / Mathf.Max(spec.tileMeters, 0.01f);
            m.SetTextureScale("_BaseMap", tiling);

            SetMap(m, "_BumpMap", normal, "_NORMALMAP");
            m.SetFloat("_BumpScale", spec.normalStrength);
            SetMap(m, "_MetallicGlossMap", metallicSmooth, "_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", spec.smoothness);
            m.SetFloat("_Metallic", 0f);
            SetMap(m, "_OcclusionMap", ao, "_OCCLUSIONMAP");
            m.SetFloat("_OcclusionStrength", 1f);

            bool clip = opacity != null;
            m.SetFloat("_AlphaClip", clip ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.5f);
            if (clip) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", clip ? 0f : 2f); // grates are seen from both sides
            m.renderQueue = clip ? 2450 : -1;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A plain emissive material (lamp bulbs); EmissiveSync sets its colour per light.</summary>
        public static Material Bulb()
        {
            EnsureFolder(MaterialDir);
            string path = MaterialDir + "/M_Bulb.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.75f));
            m.SetFloat("_Smoothness", 0.85f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            m.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.6f) * 4f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SetMap(Material m, string property, string path, string keyword)
        {
            Texture2D tex = path != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(path) : null;
            m.SetTexture(property, tex);
            if (tex != null) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        private static string Find(string dir, string id, string map)
        {
            foreach (string ext in new[] { ".jpg", ".png" })
            {
                string p = $"{dir}/{id}_2K-JPG_{map}{ext}";
                if (File.Exists(p)) return p;
                p = $"{dir}/{id}_{map}{ext}";
                if (File.Exists(p)) return p;
            }
            return null;
        }

        // ---------------------------------------------------------------- packing

        /// <summary>URP's metallic map: R = metalness, A = smoothness (1 - roughness).</summary>
        private static string PackMetallicSmoothness(string dir, string id, string roughPath, string metalPath)
        {
            string outPath = $"{dir}/{id}_MetallicSmoothness.png";
            if (File.Exists(outPath)) return outPath;
            Texture2D rough = Load(roughPath);
            Texture2D metal = metalPath != null ? Load(metalPath) : null;
            if (metal != null && (metal.width != rough.width || metal.height != rough.height)) metal = null;

            Color32[] r = rough.GetPixels32();
            Color32[] m = metal != null ? metal.GetPixels32() : null;
            var result = new Color32[r.Length];
            for (int i = 0; i < r.Length; i++)
                result[i] = new Color32(m != null ? m[i].r : (byte)0, 0, 0, (byte)(255 - r[i].r));
            Save(outPath, rough.width, rough.height, result);
            Object.DestroyImmediate(rough);
            if (metal != null) Object.DestroyImmediate(metal);
            return outPath;
        }

        /// <summary>Colour with the opacity map in alpha (for cut-out grates).</summary>
        private static string PackAlbedoAlpha(string dir, string id, string colorPath, string opacityPath)
        {
            string outPath = $"{dir}/{id}_ColorAlpha.png";
            if (File.Exists(outPath)) return outPath;
            Texture2D color = Load(colorPath);
            Texture2D opacity = Load(opacityPath);
            Color32[] c = color.GetPixels32();
            Color32[] o = opacity.GetPixels32();
            if (o.Length == c.Length)
                for (int i = 0; i < c.Length; i++) c[i].a = o[i].r;
            Save(outPath, color.width, color.height, c);
            Object.DestroyImmediate(color);
            Object.DestroyImmediate(opacity);
            return outPath;
        }

        private static Texture2D Load(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            return t;
        }

        private static void Save(string path, int w, int h, Color32[] pixels)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(pixels);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
        }

        private static void Configure(string path, bool srgb, bool normalMap, bool alpha)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
            TextureImporterType type = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            TextureImporterAlphaSource alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (ti.textureType == type && ti.sRGBTexture == srgb && ti.anisoLevel == 8 && ti.alphaSource == alphaSource &&
                ti.maxTextureSize == 2048) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.alphaSource = alphaSource;
            ti.alphaIsTransparency = false;
            ti.anisoLevel = 8;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
