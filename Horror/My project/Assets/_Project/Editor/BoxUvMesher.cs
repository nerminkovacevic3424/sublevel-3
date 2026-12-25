using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// The level is built from scaled cubes, whose default UVs stretch one texture over a whole
    /// wall. This gives each block its own cube mesh with UVs in world metres (same shape, same
    /// collider), so textures tile at real-world size and line up across neighbouring blocks.
    /// The meshes are stored in one asset per scene, rebuilt every run.
    /// </summary>
    public static class BoxUvMesher
    {
        private const string Dir = "Assets/_Project/Generated";

        private static readonly Vector3[] FaceNormals =
            { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>
        /// Re-meshes every cube renderer the filter accepts. Returns how many were changed.
        /// </summary>
        public static int Apply(string sceneName, IEnumerable<MeshRenderer> renderers)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project", "Generated");
            string path = $"{Dir}/BoxMeshes_{sceneName}.asset";

            // Pick the blocks first: deleting the old asset below empties their mesh references.
            var targets = new List<MeshFilter>();
            foreach (MeshRenderer r in renderers)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                string meshName = filter.sharedMesh.name;
                if (meshName == "Cube" || meshName.StartsWith("Box_")) targets.Add(filter);
            }

            AssetDatabase.DeleteAsset(path); // rebuilt from scratch
            var container = new Mesh { name = "BoxMeshes_" + sceneName }; // empty holder for the sub-assets
            AssetDatabase.CreateAsset(container, path);
            int count = 0;
            foreach (MeshFilter filter in targets)
            {
                MeshRenderer r = filter.GetComponent<MeshRenderer>();
                Mesh mesh = Build(r.transform);
                mesh.name = $"Box_{count}_{r.name}";
                AssetDatabase.AddObjectToAsset(mesh, container);
                filter.sharedMesh = mesh;
                count++;
            }
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
            return count;
        }

        /// <summary>A unit cube (same as Unity's) whose UVs are world-space metres.</summary>
        private static Mesh Build(Transform t)
        {
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            foreach (Vector3 n in FaceNormals)
            {
                // Two axes spanning the face, picked so textures stay upright on walls.
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, n);
                Vector3 v = Mathf.Abs(n.y) > 0.5f ? Vector3.forward * Mathf.Sign(n.y) : Vector3.up;
                int start = verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    float su = (i == 1 || i == 2) ? 0.5f : -0.5f;
                    float sv = (i >= 2) ? 0.5f : -0.5f;
                    Vector3 local = n * 0.5f + u * su + v * sv;
                    verts.Add(local);
                    normals.Add(n);
                    Vector3 world = t.TransformPoint(local);
                    Vector3 wu = t.TransformDirection(u).normalized;
                    Vector3 wv = t.TransformDirection(v).normalized;
                    uvs.Add(new Vector2(Vector3.Dot(world, wu), Vector3.Dot(world, wv)));
                }
                tris.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            FixWinding(mesh);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Makes every triangle face along its vertex normal (so nothing renders inside out).</summary>
        private static void FixWinding(Mesh mesh)
        {
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 faceNormal = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (Vector3.Dot(faceNormal, n[t[i]]) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            mesh.triangles = t;
        }
    }

}
