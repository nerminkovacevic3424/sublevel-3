using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Hands the imported weapons to Blender (Tools/Weapons/In): every moving part with its pivot, in the gun's own space
    /// (+z barrel, +y up, metres), and the pictures. Tools/Weapons/forge.py makes the improved ones out of them.
    /// </summary>
    public static class WeaponExport
    {
        private const string Out = "D:/HorrorShooter/Tools/Weapons/In";

        /// <summary>Imports the downloaded originals for a moment, writes them out, and puts the finished ones back.</summary>
        public static void Run()
        {
            ArtImporter.UseMade = false;
            try { ArtImporter.ImportWeapons(); Write(); }
            finally { ArtImporter.UseMade = true; ArtImporter.ImportWeapons(); }
        }

        private static void Write()
        {
            foreach (string name in new[] { "Pistol", "Shotgun", "Revolver", "SMG", "Rifle", "FlareGun", "FireAxe", "Pipe" })
            {
                GameObject prefab = ArtImporter.Prefab(name);
                string dir = $"{Out}/{name}";
                Directory.CreateDirectory(dir);
                using (var w = new BinaryWriter(File.Create(dir + "/parts.bin")))
                {
                    MeshFilter[] parts = prefab.GetComponentsInChildren<MeshFilter>(true);
                    w.Write(parts.Length);
                    foreach (MeshFilter f in parts)
                    {
                        byte[] id = System.Text.Encoding.ASCII.GetBytes(f.name.PadRight(16));
                        w.Write(id);
                        Mesh m = f.sharedMesh;
                        Vector3 at = f.transform.localPosition;
                        w.Write(at.x); w.Write(at.y); w.Write(at.z);
                        w.Write(m.vertexCount); w.Write(m.triangles.Length);
                        foreach (Vector3 v in m.vertices) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                        foreach (Vector3 v in m.normals) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                        foreach (Vector2 v in m.uv) { w.Write(v.x); w.Write(v.y); }
                        foreach (int i in m.triangles) w.Write(i);
                    }
                }
                string from = $"{ArtImporter.Output}/{name}/{name}";
                foreach (string map in new[] { "Color", "Normal", "Mask" })
                    foreach (string ext in new[] { ".png", ".jpg" })
                        if (File.Exists($"{from}_{map}{ext}")) File.Copy($"{from}_{map}{ext}", $"{dir}/{map}{ext}", true);
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{from}.mat");
                Color c = mat.GetColor("_BaseColor");
                File.WriteAllText(dir + "/tint.txt", FormattableString.Invariant($"{c.r} {c.g} {c.b} {mat.GetFloat("_Smoothness")}"));
            }
            Debug.Log("[Weapons] Handed to Blender.");
        }
    }
}
