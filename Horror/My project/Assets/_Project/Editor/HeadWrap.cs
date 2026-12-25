using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Winds gauze round a posed head: every turn is a flat band that follows the skin, and is pulled straight
    /// over hollows (behind the ears, under the chin) the way real cloth is.
    /// </summary>
    internal sealed class HeadWrap : System.IDisposable
    {
        private const int Steps = 96;
        private readonly GameObject temp;
        private readonly List<MeshCollider> skins = new List<MeshCollider>();
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Vector3> outwards = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        private readonly List<MeshCollider> heads = new List<MeshCollider>();

        /// <summary>chin and up: the bandage only touches skin above that plane, so it isn't pulled out by a collar.</summary>
        internal HeadWrap(GameObject body, Vector3 chin, Vector3 up)
        {
            temp = new GameObject("HeadWrap") { hideFlags = HideFlags.HideAndDontSave };
            foreach (SkinnedMeshRenderer skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                Matrix4x4 m = skin.transform.localToWorldMatrix;
                mesh.vertices = mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                var c = temp.AddComponent<MeshCollider>();
                c.sharedMesh = mesh;
                skins.Add(c);
                Vector3[] v3 = mesh.vertices;
                var kept = new List<int>();
                for (int m1 = 0; m1 < mesh.subMeshCount; m1++)
                {
                    if (!skin.sharedMaterials[Mathf.Min(m1, skin.sharedMaterials.Length - 1)].name.Contains("Skin")) continue;
                    int[] t = mesh.GetTriangles(m1);
                    for (int i = 0; i < t.Length; i += 3)
                        if (Vector3.Dot((v3[t[i]] + v3[t[i + 1]] + v3[t[i + 2]]) / 3f - chin, up) > 0f) kept.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
                }
                if (kept.Count == 0) continue;
                var head = temp.AddComponent<MeshCollider>();
                head.sharedMesh = new Mesh { indexFormat = mesh.indexFormat, vertices = v3, triangles = kept.ToArray() };
                heads.Add(head);
            }
        }

        /// <summary>How far the skin is from "from", looking inwards along "dir" (which points outwards).</summary>
        private float Reach(Vector3 from, Vector3 dir)
        {
            const float far = 0.19f;
            float best = 0.05f;
            foreach (MeshCollider c in heads)
                if (c.Raycast(new Ray(from + dir * far, -dir), out RaycastHit hit, far)) best = Mathf.Max(best, far - hit.distance);
            return best;
        }

        /// <summary>
        /// One turn. normal = the axis it goes round; ahead = where angle 0 is; thick = how far it lies off the skin;
        /// arc (degrees) = only this part of the turn, with rounded ends (for a stain on it).
        /// </summary>
        internal void Turn(Vector3 centre, Vector3 normal, Vector3 ahead, float width, float thick, Vector2? arc = null)
        {
            normal.Normalize();
            Vector3 f = Vector3.ProjectOnPlane(ahead, normal).normalized, r = Vector3.Cross(normal, f);
            float[] across = { -0.5f, -0.42f, -0.15f, 0.15f, 0.42f, 0.5f }, lift = { -0.0018f, 0f, 0.0004f, 0.0004f, 0f, -0.0018f };
            int rows = across.Length, first = points.Count;
            var far = new float[rows, Steps];
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < Steps; i++)
                {
                    float a = i * 2f * Mathf.PI / Steps;
                    far[j, i] = Reach(centre + normal * (across[j] * 0.055f), f * Mathf.Cos(a) + r * Mathf.Sin(a));
                }
                for (int pass = 0; pass < 500; pass++) // pulled tight over the hollows
                    for (int i = 0; i < Steps; i++) far[j, i] = Mathf.Max(far[j, i], (far[j, (i + Steps - 1) % Steps] + far[j, (i + 1) % Steps]) * 0.5f * Mathf.Cos(2f * Mathf.PI / Steps));
            }
            for (int i = 0; i <= Steps; i++)
            {
                float a = i * 2f * Mathf.PI / Steps, narrow = 1f;
                if (arc is Vector2 part) { a = Mathf.Lerp(part.x, part.y, i / (float)Steps) * Mathf.Deg2Rad; float k = i * 2f / Steps - 1f; narrow = Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)) * (1f + 0.12f * Mathf.Sin(i * 0.9f)); }
                float at = Mathf.Repeat(a / (2f * Mathf.PI), 1f) * Steps;
                int i0 = (int)at % Steps, i1 = (i0 + 1) % Steps;
                Vector3 dir = f * Mathf.Cos(a) + r * Mathf.Sin(a);
                for (int j = 0; j < rows; j++)
                {
                    // The skin was measured across the same width for every band; read it where this one lies.
                    float v = Mathf.Clamp(across[j] * width * narrow / 0.055f, -0.5f, 0.5f);
                    int j0 = 0;
                    while (j0 < rows - 2 && across[j0 + 1] < v) j0++;
                    float t = Mathf.InverseLerp(across[j0], across[j0 + 1], v);
                    float d = Mathf.Lerp(Mathf.Lerp(far[j0, i0], far[j0, i1], at - (int)at), Mathf.Lerp(far[j0 + 1, i0], far[j0 + 1, i1], at - (int)at), t);
                    points.Add(centre + normal * (across[j] * width * narrow) + dir * (d + thick + (arc.HasValue ? 0f : lift[j])));
                    outwards.Add(dir);
                    uvs.Add(new Vector2(a * 1.6f, across[j] * width * 18f));
                }
            }
            for (int i = 0; i < Steps; i++)
                for (int j = 0; j < rows - 1; j++)
                {
                    int p = first + i * rows + j;
                    triangles.AddRange(new[] { p, p + 1, p + rows, p + 1, p + rows + 1, p + rows });
                }
        }

        /// <summary>The first cloth or skin a ray meets, or null.</summary>
        internal Vector3? Meet(Vector3 from, Vector3 dir, float far, out Vector3 normal)
        {
            float best = far;
            Vector3? at = null;
            normal = -dir;
            foreach (MeshCollider c in skins)
                if (c.Raycast(new Ray(from, dir), out RaycastHit hit, best)) { best = hit.distance; at = hit.point; normal = hit.normal; }
            return at;
        }

        /// <summary>A rubber tube through these points.</summary>
        internal void Tube(IList<Vector3> path, float radius)
        {
            const int sides = 8;
            int first = points.Count;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Quaternion turn = Quaternion.LookRotation(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up);
                for (int k = 0; k <= sides; k++) { float a = k * 2f * Mathf.PI / sides; points.Add(path[i] + turn * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius); uvs.Add(new Vector2(k, i)); }
            }
            for (int i = 0; i < path.Count - 1; i++)
                for (int k = 0; k < sides; k++) { int p = first + i * (sides + 1) + k; triangles.AddRange(new[] { p, p + 1, p + sides + 1, p + 1, p + sides + 2, p + sides + 1 }); }
        }

        /// <summary>The skirt of a coat, open in the middle, over the legs of somebody who sits facing +z and down beside them.</summary>
        internal void Skirt(Vector3 hips, float front)
        {
            const int nx = 22, nz = 16;
            foreach (float s in new[] { -1f, 1f })
            {
                int first = points.Count;
                var at = new Vector3[nz + 1, nx + 1];
                var lies = new float[nz + 1, nx + 1];
                for (int j = 0; j <= nz; j++)
                {
                    float z = hips.z + 0.03f + front * j / nz, x = 0.035f + 0.04f * j / nz, y = 0f;
                    for (int i = 0; i <= nx; i++)
                    {
                        Vector3? on = Meet(new Vector3(hips.x + s * x, hips.y + 0.13f, z), Vector3.down, 0.4f, out _);
                        lies[j, i] = on.HasValue ? on.Value.y + 0.01f : -9f;
                        y = i == 0 ? Mathf.Max(lies[j, i], hips.y + 0.02f) : Mathf.Max(lies[j, i], y - 0.02f);
                        at[j, i] = new Vector3(hips.x + s * (x + 0.004f * Mathf.Sin(z * 40f)), y, z);
                        x += y > lies[j, i] + 0.001f ? 0.004f : 0.013f; // where nothing holds it up it hangs
                    }
                }
                for (int pass = 0; pass < 12; pass++) // cloth has no steps in it
                    for (int j = 0; j <= nz; j++)
                        for (int i = 0; i <= nx; i++)
                        {
                            Vector3 mean = (at[Mathf.Max(j - 1, 0), i] + at[Mathf.Min(j + 1, nz), i]) * 0.5f;
                            at[j, i] = new Vector3(Mathf.Lerp(at[j, i].x, mean.x, 0.5f), Mathf.Max(lies[j, i], Mathf.Lerp(at[j, i].y, mean.y, 0.5f)), at[j, i].z);
                        }
                for (int j = 0; j <= nz; j++)
                    for (int i = 0; i <= nx; i++) { points.Add(at[j, i]); uvs.Add(new Vector2(i / (float)nx, j / (float)nz)); }
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++) { int p = first + j * (nx + 1) + i; triangles.AddRange(new[] { p, p + nx + 1, p + 1, p + 1, p + nx + 1, p + nx + 2 }); }
            }
        }

        /// <summary>Everything wound since the last call becomes one object, its mesh saved at "path".</summary>
        internal GameObject Finish(string name, Transform parent, Material material, string path)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (outwards.Count == points.Count) // where two turns cross, the folds are too small to shade
                mesh.normals = mesh.normals.Select((n, i) => ((Vector3.Dot(n, outwards[i]) < 0f ? -n : n) * 0.5f + outwards[i]).normalized).ToArray();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            points.Clear(); outwards.Clear(); uvs.Clear(); triangles.Clear();
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public void Dispose() => Object.DestroyImmediate(temp);
    }
}
