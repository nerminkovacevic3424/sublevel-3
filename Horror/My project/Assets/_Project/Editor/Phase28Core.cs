using System.Collections.Generic;
using System.IO;
using System.Linq;
using HorrorGame.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using K = HorrorGame.EditorTools.Phase11LevelBuilder;
using P6 = HorrorGame.EditorTools.Phase6GameLoopBuilder;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The reactor (phase 28): a burst vessel, its lid thrown up against the ceiling, and the living thing that grows out of it.
    /// The model is made by Tools/Core/core.py (Blender) and comes in as Models/Source~/Made/Core.glb: one node per material.
    /// </summary>
    internal static class Phase28Core
    {
        private const string Pictures = "Assets/_Project/Art/Textures/Phase28/", Meshes = "Assets/_Project/Art/Models/Generated/Core";
        private static readonly Vector3 Centre = new Vector3(180f, 0f, 13f);

        internal static Material Flesh()
        {
            Material m = K.Lit("P28_Flesh", Color.white, 0f, 0.78f);
            m.SetTexture("_BaseMap", Picture("Flesh", false));
            m.SetTexture("_BumpMap", Picture("Flesh_N", true));
            m.SetFloat("_BumpScale", 1.3f);
            m.SetTexture("_EmissionMap", Picture("Flesh_E", false));
            m.EnableKeyword("_NORMALMAP");
            Lit(m, new Color(0.05f, 0.42f, 0.16f));
            m.SetTextureScale("_BaseMap", Vector2.one * 0.8f);
            return m;
        }

        internal static Material Vein()
        {
            Material m = K.Lit("P28_Vein", new Color(0.05f, 0.22f, 0.1f), 0f, 0.7f);
            Lit(m, new Color(0.3f, 1.7f, 0.65f));
            return m;
        }

        private static void Lit(Material m, Color glow)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", glow);
            EditorUtility.SetDirty(m);
        }

        private static Texture2D Picture(string name, bool normal)
        {
            string path = Pictures + name + ".png";
            var i = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (i.textureType != type || i.anisoLevel != 4) { i.textureType = type; i.anisoLevel = 4; i.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Metal(string name, string picture, string normal, Color tint, float metallic, float smooth)
        {
            Material m = K.Lit("P28_" + name, tint, metallic, smooth);
            if (picture != null) m.SetTexture("_BaseMap", Picture(picture, false));
            if (normal != null) { m.SetTexture("_BumpMap", Picture(normal, true)); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Cull", 0f); // the torn vessel is seen from inside too
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Takes the plain green column out of the hall and puts the reactor there.</summary>
        internal static void Place()
        {
            GameObject old = GameObject.Find("Reactor");
            if (old != null) Object.DestroyImmediate(old);
            GameObject light = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).First(l => l.name == "CoreLight").gameObject;
            Transform was = light.transform.parent;
            foreach (Renderer r in was.GetComponentsInChildren<Renderer>(true)) // what can be bumped into stays, unseen
                if (r.TryGetComponent(out Collider _)) r.enabled = false; else r.gameObject.SetActive(false);

            Transform root = new GameObject("Reactor").transform;
            root.SetPositionAndRotation(Centre, Quaternion.Euler(0f, 62f, 0f)); // the wound looks at the way in, and at Tom's window
            var look = new Dictionary<string, Material>
            {
                { "Core_Flesh", Flesh() }, { "Core_Vein", Vein() }, { "Core_Cable", K.Lit("P28_Cable", new Color(0.02f, 0.02f, 0.02f), 0f, 0.45f) },
                { "Core_Steel", Metal("CoreSteel", "WornSteel", "HeavyRust_N", new Color(1.1f, 1.1f, 1.1f), 0.6f, 0.45f) },
                { "Core_Rust", Metal("CoreRust", "HeavyRust", "HeavyRust_N", Color.white, 0.25f, 0.28f) },
                { "Core_Dark", Metal("CoreDark", "WornSteel", "HeavyRust_N", new Color(0.35f, 0.35f, 0.36f), 0.5f, 0.35f) },
            };
            Directory.CreateDirectory(Meshes);
            var gltf = new GltfModel($"{ArtImporter.Source}/Made/Core.glb");
            var made = new Dictionary<string, GameObject>();
            for (int n = 0; n < gltf.Nodes.Count; n++)
            {
                if (gltf.Nodes[n].mesh < 0) continue;
                string name = gltf.Nodes[n].name, path = $"{Meshes}/{name}.asset";
                GltfModel.Primitive p = gltf.Read(n)[0];
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.indexFormat = p.positions.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(p.positions);
                mesh.SetNormals(p.normals);
                mesh.SetUVs(0, p.uvs);
                mesh.SetTriangles(p.triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = look[name];
                made[name] = go;
            }
            Transform body = new GameObject("Living").transform;
            body.SetParent(root, false);
            made["Core_Flesh"].transform.SetParent(body, false);
            made["Core_Vein"].transform.SetParent(body, false);
            made["Core_Vein"].GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // ---- light: from the wound, from above, and red from under the lid
            light.transform.position = Centre + root.rotation * new Vector3(0f, 2.9f, 2.5f);
            Light main = light.GetComponent<Light>();
            main.color = new Color(0.38f, 1f, 0.55f);
            main.intensity = 5f;
            Light Extra(string name, Vector3 at, Color c, float intensity, float range)
            {
                Light l = K.Lamp(name, root, Vector3.zero, c, intensity, range, false, false, false);
                l.transform.position = Centre + root.rotation * at;
                return l;
            }
            Light back = Extra("CoreBack", new Vector3(-0.6f, 3.4f, -2.6f), new Color(0.35f, 1f, 0.6f), 3f, 9f);
            Extra("CoreLid", new Vector3(0f, 5.1f, 1.2f), new Color(1f, 0.32f, 0.16f), 1.6f, 4.5f);

            var beat = new GameObject("Beat").AddComponent<AudioSource>();
            beat.transform.SetParent(root, false);
            beat.transform.localPosition = Vector3.up * 2f;
            beat.playOnAwake = false; beat.spatialBlend = 1f; beat.minDistance = 3f; beat.maxDistance = 26f; beat.rolloffMode = AudioRolloffMode.Linear; beat.dopplerLevel = 0f; beat.volume = 0.6f;
            beat.clip = HorrorSounds.Clip("CoreBeat");
            var pulse = root.gameObject.AddComponent<CorePulse>();
            P6.Set(pulse, ("body", body), ("beat", beat));
            P6.SetArray(pulse, "glowing", new Object[] { made["Core_Flesh"].GetComponent<Renderer>(), made["Core_Vein"].GetComponent<Renderer>() });
            P6.SetArray(pulse, "lights", new Object[] { main, back });
        }
    }
}
