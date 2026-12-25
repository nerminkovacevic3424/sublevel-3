using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Turns the downloaded model files (Art/Models/Source~, a folder Unity itself skips) into ready
    /// prefabs: Art/Models/Generated/&lt;Name&gt;/&lt;Name&gt;.prefab. Each gun is turned barrel-forward,
    /// scaled to real size and split into the parts that move. Runs only when something changed.
    /// Credits and licences for every model: Docs/Phase18_Setup.md, and the credits at the end of the game.
    /// </summary>
    public static class ArtImporter
    {
        private const int Version = 4;
        private const string Root = "Assets/_Project/Art/Models";
        internal const string Source = Root + "/Source~";
        internal const string Output = Root + "/Generated";

        /// <summary>One moving piece of a weapon: which nodes of the file it is made of and the point it turns around.</summary>
        private sealed class Part
        {
            public string name;
            public int[] nodes;
            public int[] joints;   // only the triangles that follow these bones of a skinned file
            public Vector3? pivot; // in the file's own coordinates; the weapon's origin if not set
        }

        private sealed class Job
        {
            public string name, file;
            public Vector3 forward = Vector3.forward, up = Vector3.up; // directions in mirrored file space that become +z and +y
            public Vector3 origin;                                     // in the file's own coordinates
            public Vector3 scale = Vector3.one;
            public int relativeTo = -1;                                // read positions relative to this (tilted) node
            public Part[] parts;
            public Color tint = Color.white;
            public float smoothness = 1f;                              // multiplies the smoothness map
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly Job[] Weapons =
        {
            new Job
            {
                name = "Pistol", file = "Pistol/service_pistol.gltf", forward = Vector3.left,
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 0 } },
                    new Part { name = "Slide", nodes = new[] { 1 } },
                    new Part { name = "Magazine", nodes = new[] { 2 }, pivot = V(-0.1f, 0f, 0f) },
                    new Part { name = "Hammer", nodes = new[] { 5 }, pivot = V(-0.029f, 0.0494f, 0f) },
                    new Part { name = "Trigger", nodes = new[] { 6 }, pivot = V(0.0512f, 0.0358f, 0f) },
                    new Part { name = "Round", nodes = new[] { 4 }, pivot = V(0.054f, -0.022f, -0.001f) },
                },
            },
            new Job
            {
                name = "Shotgun", file = "Shotgun.glb", forward = Vector3.right, origin = V(-32.3f, 43.8f, 0.3205f), scale = Vector3.one * 0.133f, tint = new Color(1.4f, 1.4f, 1.4f),
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 44, 46, 56, 60, 62, 64, 66, 68, 70, 74, 76, 78, 80, 82 } },
                    new Part { name = "Pump", nodes = new[] { 72, 54 } },
                    new Part { name = "Bolt", nodes = new[] { 48, 52 } },
                    new Part { name = "Trigger", nodes = new[] { 58 }, pivot = V(-32f, 43.67f, 0.3205f) },
                },
            },
            new Job
            {
                name = "Revolver", file = "Revolver.glb", forward = Vector3.right, origin = V(2.5f, 0.6f, 0.2085f), scale = Vector3.one * 0.0227f,
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 6, 8, 10, 12, 14, 20, 22, 24, 30, 32 } },
                    new Part { name = "Cylinder", nodes = new[] { 4, 16, 28 }, pivot = V(0.76f, 1.848f, 0.2277f) },
                    new Part { name = "Hammer", nodes = new[] { 26 }, pivot = V(2.45f, 1.85f, 0.2085f) },
                    new Part { name = "Trigger", nodes = new[] { 18 }, pivot = V(1.3f, 0.3f, 0.18f) },
                },
            },
            new Job
            {
                name = "SMG", file = "SMG.glb", forward = Vector3.back, origin = V(0.008f, 0.15f, -0.1f), scale = Vector3.one * 0.177f,
                tint = new Color(2f, 2f, 2.05f), // the picture is almost black; the levels are too
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 4, 6, 8, 10, 18, 20 } },
                    new Part { name = "Magazine", nodes = new[] { 16 }, pivot = V(-0.01f, -0.2f, -0.1f) },
                    new Part { name = "Bolt", nodes = new[] { 12, 14 } },
                    new Part { name = "Trigger", nodes = new[] { 22 }, pivot = V(0f, 0.22f, -0.33f) },
                },
            },
            new Job
            {
                name = "Rifle", file = "Rifle.glb", forward = Vector3.back, origin = V(0f, 13.5f, 207f), scale = Vector3.one * 0.00073f, tint = new Color(0.5f, 0.5f, 0.52f), smoothness = 0.7f,
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 17 }, joints = new[] { 1, 4 } },
                    new Part { name = "Bolt", nodes = new[] { 17 }, joints = new[] { 2 } },
                    new Part { name = "Magazine", nodes = new[] { 17 }, joints = new[] { 8 }, pivot = V(0f, 20f, 5f) },
                },
            },
            new Job
            {
                name = "FlareGun", file = "FlareGun.glb", forward = Vector3.down, up = Vector3.forward, relativeTo = 8,
                origin = V(0f, -0.04f, 0.06f), scale = Vector3.one * 0.65f,
                parts = new[]
                {
                    new Part { name = "Body", nodes = new[] { 8 } },
                    new Part { name = "Barrel", nodes = new[] { 14 }, pivot = V(0f, -0.14f, 0.085f) },
                    new Part { name = "Hammer", nodes = new[] { 12 }, pivot = V(0f, -0.02f, 0.105f) },
                    new Part { name = "Trigger", nodes = new[] { 10 }, pivot = V(0f, -0.06f, 0.085f) },
                },
            },
            new Job
            {
                name = "FireAxe", file = "FireAxe.glb", relativeTo = 4, origin = V(0f, 25f, 0f), scale = Vector3.one * 0.0079f, forward = Vector3.right,
                parts = new[] { new Part { name = "Body", nodes = new[] { 4 } } },
            },
            new Job
            {
                name = "Pipe", file = "Pipe/modular_industrial_pipes_01.gltf", origin = V(0.4f, -0.7f, -0.025f), scale = V(0.2f, 0.72f, 0.2f),
                parts = new[] { new Part { name = "Body", nodes = new[] { 0 } } },
            },
        };

        [MenuItem("Horror/Tools/Import Downloaded Models")]
        public static void ForceImport() => Import(true);

        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Output}/{name}/{name}.prefab");

        /// <summary>For the bridge.</summary>
        public static void ImportMissing() => Import();

        /// <summary>Makes every prefab that is missing or out of date.</summary>
        public static void Import(bool force = false)
        {
            string stampPath = Output + "/version.txt";
            bool current = File.Exists(stampPath) && File.ReadAllText(stampPath).Trim() == Version.ToString();
            force |= !current;
            Directory.CreateDirectory(Output);
            foreach (Job job in Weapons)
                if (force || Prefab(job.name) == null) ImportWeapon(job);
            if (force || Prefab("Arms") == null) ImportArms();
            if (force || Prefab("Body") == null) ImportBody();
            File.WriteAllText(stampPath, Version.ToString());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Only the player's arms and body again.</summary>
        public static void People()
        {
            ImportArms();
            ImportBody();
            AssetDatabase.SaveAssets();
        }

        // ============================================================================ weapons

        private static void ImportWeapon(Job job)
        {
            string file = $"{Source}/{job.file}";
            if (!File.Exists(file)) { Debug.LogWarning("[Models] Missing " + file); return; }
            var gltf = new GltfModel(file);
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(job.forward, job.up));
            Vector3 origin = GltfModel.Flip(job.origin);
            Vector3 Place(Vector3 p) => Vector3.Scale(turn * (p - origin), job.scale);

            var root = new GameObject(job.name);
            var meshes = new List<Mesh>();
            int materialIndex = -1;
            foreach (Part part in job.parts)
            {
                Vector3 pivot = part.pivot.HasValue ? Place(GltfModel.Flip(part.pivot.Value)) : Vector3.zero;
                var verts = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var tris = new List<int>();
                foreach (int node in part.nodes)
                    foreach (GltfModel.Primitive p in gltf.Read(node, job.relativeTo))
                    {
                        int first = verts.Count;
                        materialIndex = p.material;
                        foreach (Vector3 v in p.positions) verts.Add(Place(v) - pivot);
                        foreach (Vector3 n in p.normals)
                            normals.Add(Vector3.Scale(turn * n, V(1f / job.scale.x, 1f / job.scale.y, 1f / job.scale.z)).normalized);
                        uvs.AddRange(p.uvs);
                        for (int t = 0; t < p.triangles.Length; t += 3)
                        {
                            if (part.joints != null && System.Array.IndexOf(part.joints, Strongest(p, p.triangles[t])) < 0) continue;
                            for (int k = 0; k < 3; k++) tris.Add(first + p.triangles[t + k]);
                        }
                    }
                if (part.joints != null) DropUnused(ref verts, ref normals, ref uvs, tris);
                var mesh = new Mesh { name = part.name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                meshes.Add(mesh);

                var go = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pivot;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            Material mat = SaveMaterial(gltf.ReadMaterial(materialIndex), job.name, job.name, job.tint, job.smoothness);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            Save(root, job.name, meshes);
        }

        /// <summary>The bone that moves this corner most.</summary>
        private static int Strongest(GltfModel.Primitive p, int vertex)
        {
            Vector4 w = p.weights[vertex];
            int best = 0;
            for (int i = 1; i < 4; i++) if (w[i] > w[best]) best = i;
            return (int)p.joints[vertex][best];
        }

        private static void DropUnused(ref List<Vector3> verts, ref List<Vector3> normals, ref List<Vector2> uvs, List<int> tris)
        {
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>();
            for (int i = 0; i < tris.Count; i++)
            {
                if (!map.TryGetValue(tris[i], out int to))
                {
                    map[tris[i]] = to = v.Count;
                    v.Add(verts[tris[i]]); n.Add(normals[tris[i]]); u.Add(uvs[tris[i]]);
                }
                tris[i] = to;
            }
            verts = v; normals = n; uvs = u;
        }

        // ============================================================================ skinned models

        private sealed class Skinned
        {
            public GameObject root;
            public Transform[] bones;
            public Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
        }

        /// <summary>
        /// A clean skeleton in the pose of the file: no scales, and every bone's z axis points along the
        /// bone. "up" gives the direction of a bone's y axis, so bending is always a turn around x.
        /// </summary>
        private static Skinned BuildSkeleton(GltfModel g, string name, float scale, System.Func<string, string> clean, System.Func<string, Vector3, Vector3> up,
            System.Func<string, string> next = null)
        {
            var s = new Skinned { root = new GameObject(name) };
            int[] joints = g.Joints;
            s.bones = new Transform[joints.Length];
            var index = new Dictionary<int, int>();
            for (int i = 0; i < joints.Length; i++) index[joints[i]] = i;
            for (int i = 0; i < joints.Length; i++)
            {
                s.bones[i] = new GameObject(clean(g.Nodes[joints[i]].name)).transform;
                s.byName[s.bones[i].name] = s.bones[i];
            }
            for (int i = 0; i < joints.Length; i++)
            {
                int p = g.ParentOf(joints[i]);
                s.bones[i].SetParent(index.TryGetValue(p, out int pi) ? s.bones[pi] : s.root.transform, false);
            }
            // Parents come before children in the file, so setting world poses in order is safe.
            for (int i = 0; i < joints.Length; i++)
            {
                Vector3 at = g.JointPosition(joints[i]) * scale;
                Vector3 along = Vector3.zero;
                string wanted = next?.Invoke(s.bones[i].name);
                if (wanted != null) along = g.JointPosition(joints[System.Array.FindIndex(s.bones, b => b.name == wanted)]) * scale - at;
                else foreach (int j in joints)
                    if (g.ParentOf(j) == joints[i]) { along = g.JointPosition(j) * scale - at; break; }
                Quaternion turn;
                if (along.sqrMagnitude > 1e-8f) turn = Quaternion.LookRotation(along, up(s.bones[i].name, along.normalized));
                else turn = s.bones[i].parent != null ? s.bones[i].parent.rotation : Quaternion.identity;
                s.bones[i].SetPositionAndRotation(at, turn);
            }
            return s;
        }

        private static Mesh BuildSkinnedMesh(GltfModel g, Skinned s, string name, float scale, List<Material> materials,
            Material[] all, System.Func<int, int, bool> keep)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var subs = new List<List<int>>();
            for (int n = 0; n < g.Nodes.Count; n++)
            {
                if (g.Nodes[n].mesh < 0) continue;
                foreach (GltfModel.Primitive p in g.Read(n))
                {
                    int first = verts.Count;
                    var tris = new List<int>();
                    for (int t = 0; t + 2 < p.triangles.Length; t += 3)
                    {
                        if (keep != null && !(keep(n, Main(p, p.triangles[t])) && keep(n, Main(p, p.triangles[t + 1])) && keep(n, Main(p, p.triangles[t + 2])))) continue;
                        for (int k = 0; k < 3; k++) tris.Add(first + p.triangles[t + k]);
                    }
                    if (tris.Count == 0) continue;
                    foreach (Vector3 v in p.positions) verts.Add(v * scale);
                    normals.AddRange(p.normals);
                    uvs.AddRange(p.uvs);
                    for (int i = 0; i < p.positions.Length; i++)
                        weights.Add(new BoneWeight
                        {
                            boneIndex0 = (int)p.joints[i].x, boneIndex1 = (int)p.joints[i].y, boneIndex2 = (int)p.joints[i].z, boneIndex3 = (int)p.joints[i].w,
                            weight0 = p.weights[i].x, weight1 = p.weights[i].y, weight2 = p.weights[i].z, weight3 = p.weights[i].w,
                        });
                    subs.Add(tris);
                    materials.Add(all[p.material]);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = s.bones.Select(b => b.worldToLocalMatrix).ToArray();
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Main(GltfModel.Primitive p, int v)
        {
            Vector4 w = p.weights[v];
            int best = 0;
            for (int k = 1; k < 4; k++) if (w[k] > w[best]) best = k;
            return (int)p.joints[v][best];
        }

        private static SkinnedMeshRenderer AddSkin(Skinned s, string name, Mesh mesh, List<Material> materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(s.root.transform, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = s.bones;
            r.rootBone = s.bones[0];
            r.sharedMaterials = materials.ToArray();
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 3f); // follows the view; never culled by mistake
            r.quality = SkinQuality.Bone4;
            return r;
        }

        private const float ArmScale = 0.96f; // human.py makes a man of 1.80 m

        /// <summary>The first-person arms. Bones end up named L_wrist, R_point1 and so on.</summary>
        private static void ImportArms()
        {
            string file = Source + "/Arms.glb";
            if (!File.Exists(file)) { Debug.LogWarning("[Models] Missing " + file); return; }
            var g = new GltfModel(file);
            // "L_point1_08" -> "L_point1"
            string Clean(string n) { int cut = n.LastIndexOf('_'); return cut > 1 ? n.Substring(0, cut) : n; }
            var at = new Dictionary<string, Vector3>();
            foreach (int j in g.Joints) at[Clean(g.Nodes[j].name)] = g.JointPosition(j);

            // The direction the back of each hand faces, from the knuckles and the way the fingers bend.
            Vector3 Back(string side)
            {
                Vector3 across = at[side + "_pink1"] - at[side + "_point1"];
                Vector3 along = at[side + "_middle1"] - at[side + "_wrist"];
                Vector3 n = Vector3.Cross(across, along).normalized;
                Vector3 bend = at[side + "_middle4"] - at[side + "_middle1"];
                return Vector3.Dot(n, bend) > 0f ? -n : n;
            }
            Vector3 backL = Back("L"), backR = Back("R");
            Skinned s = BuildSkeleton(g, "Arms", ArmScale, Clean, (bone, along) =>
            {
                bool left = bone.StartsWith("L_");
                string side = left ? "L" : "R";
                Vector3 back = left ? backL : backR;
                if (bone.Contains("thumb")) // the thumb closes towards the fingers' second joints
                    return -(at[side + "_middle2"] - at[side + "_thumb2"]).normalized;
                if (bone.EndsWith("arm")) return Vector3.up;
                return back;
            }, bone => bone.EndsWith("wrist") ? bone.Substring(0, 2) + "middle1" : null);
            // The end joints have no child: keep them in line with the bone before.
            // Bare hands and the sleeves of the jacket.
            var all = new Material[g.MaterialCount];
            for (int i = 0; i < all.Length; i++) all[i] = SaveMaterial(g.ReadMaterial(i), "Arms", "Arms_" + g.ReadMaterial(i).name, i == 0 ? new Color(0.8f, 0.71f, 0.66f) : Color.white, 1f, 0f); // skin: pale enough under a torch
            all[1].SetFloat("_Cull", 0f); // you can look into the cuff
            all[1].doubleSidedGI = true;
            var mats = new List<Material>();
            Mesh mesh = BuildSkinnedMesh(g, s, "Arms", ArmScale, mats, all, null);
            AddSkin(s, "Skin", mesh, mats);
            Save(s.root, "Arms", new List<Mesh> { mesh });
        }

        
        public static void Outfit()
        {
            RescueHands();
            ImportWeapon(new Job {
                name="RescuePistol",file="Selection/Makarov.glb", origin=V(0,-.72f,-3.32f),scale=Vector3.one*.0121f,
                parts=new[]{
                    new Part{name="Body",nodes=new[]{6,16}},
                    new Part{name="Magazine",nodes=new[]{14}},
                    new Part{name="Slide",nodes=new[]{8,10}},
                    new Part{name="Hammer",nodes=new[]{12},pivot=V(0,3.35f,-5.95f)},
                    new Part{name="Round",nodes=new[]{4}},
                    new Part{name="Trigger",nodes=new[]{18},pivot=V(0,2.85f,.62f)}
                }});
        }
        private static void RescueHands()
        {
            string file = Source + "/Selection/Arms.glb";
            if (!File.Exists(file)) { Debug.LogWarning("[Models] Missing " + file); return; }
            var g = new GltfModel(file);
            // "L_point1_08" -> "L_point1"
            string Clean(string n) { int cut = n.LastIndexOf('_'); return cut > 1 ? n.Substring(0, cut) : n; }
            var at = new Dictionary<string, Vector3>();
            foreach (int j in g.Joints) at[Clean(g.Nodes[j].name)] = g.JointPosition(j);

            // The direction the back of each hand faces, from the knuckles and the way the fingers bend.
            Vector3 Back(string side)
            {
                Vector3 across = at[side + "_pink1"] - at[side + "_point1"];
                Vector3 along = at[side + "_middle1"] - at[side + "_wrist"];
                Vector3 n = Vector3.Cross(across, along).normalized;
                Vector3 bend = at[side + "_middle4"] - at[side + "_middle1"];
                return Vector3.Dot(n, bend) > 0f ? -n : n;
            }
            Vector3 backL = Back("L"), backR = Back("R");
            Skinned s = BuildSkeleton(g, "RescueHands", 0.01055f, Clean, (bone, along) =>
            {
                bool left = bone.StartsWith("L_");
                string side = left ? "L" : "R";
                Vector3 back = left ? backL : backR;
                if (bone.Contains("thumb")) // the thumb closes towards the fingers' second joints
                    return -(at[side + "_middle2"] - at[side + "_thumb2"]).normalized;
                if (bone.EndsWith("arm")) return Vector3.up;
                return back;
            }, bone => bone.EndsWith("wrist") ? bone.Substring(0, 2) + "middle1" : null);
            // The end joints have no child: keep them in line with the bone before.
            // Bare hands and the sleeves of the jacket.
            var all = new Material[g.MaterialCount];
            for (int i = 0; i < all.Length; i++) all[i] = SaveMaterial(g.ReadMaterial(i), "RescueHands", "Arms_" + g.ReadMaterial(i).name, i == 0 ? new Color(.82f,.83f,.8f) : Color.white, 1f, 0f); // skin: pale enough under a torch
            var mats = new List<Material>();
            Mesh mesh = BuildSkinnedMesh(g, s, "RescueHands", 0.01055f, mats, all, null);
            AddSkin(s, "Skin", mesh, mats);
            Save(s.root, "RescueHands", new List<Mesh> { mesh });
        }

        private const float BodyScale = 1f; // human.py makes a man of 1.80 m

        /// <summary>The player's body: a view mesh without head and arms (those are the view arms) and a full one for the shadow.</summary>
        private static void ImportBody()
        {
            string file = Source + "/Body.glb";
            if (!File.Exists(file)) { Debug.LogWarning("[Models] Missing " + file); return; }
            var g = new GltfModel(file);
            string Clean(string n)
            {
                int colon = n.IndexOf(':');
                if (colon >= 0) n = n.Substring(colon + 1);
                int cut = n.LastIndexOf('_');
                return cut > 1 ? n.Substring(0, cut) : n;
            }
            Skinned s = BuildSkeleton(g, "Body", BodyScale, Clean, (bone, along) =>
                Mathf.Abs(along.y) > 0.8f ? Vector3.forward : Vector3.up);
            var all = new Material[g.MaterialCount];
            for (int i = 0; i < all.Length; i++) all[i] = SaveMaterial(g.ReadMaterial(i), "Body", "Body_" + i, Color.white, 1f, 0f);

            var hidden = new HashSet<int>();
            for (int i = 0; i < s.bones.Length; i++)
            {
                string n = s.bones[i].name;
                if (n.Contains("Arm") || n.Contains("Shoulder") || n.Contains("Hand") || n.Contains("Neck") || n.Contains("Head")) hidden.Add(i);
            }
            var viewMats = new List<Material>();
            Mesh view = BuildSkinnedMesh(g, s, "BodyView", BodyScale, viewMats, all, (node, bone) => !hidden.Contains(bone));
            var fullMats = new List<Material>();
            Mesh full = BuildSkinnedMesh(g, s, "BodyFull", BodyScale, fullMats, all, null);
            AddSkin(s, "View", view, viewMats).shadowCastingMode = ShadowCastingMode.Off;
            AddSkin(s, "Shadow", full, fullMats).shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            Save(s.root, "Body", new List<Mesh> { view, full });
        }

        // ============================================================================ saving

        internal static void Save(GameObject root, string name, List<Mesh> meshes)
        {
            string dir = $"{Output}/{name}";
            Directory.CreateDirectory(dir);
            string meshPath = $"{dir}/{name}_Meshes.asset";
            // One file holds all parts. Reuse existing mesh objects so nothing that points at them breaks.
            var old = AssetDatabase.LoadAllAssetsAtPath(meshPath).OfType<Mesh>().ToDictionary(m => m.name);
            foreach (Mesh m in meshes)
            {
                Mesh target = m;
                if (old.TryGetValue(m.name, out Mesh kept))
                {
                    EditorUtility.CopySerialized(m, kept);
                    target = kept;
                }
                else if (!File.Exists(meshPath)) AssetDatabase.CreateAsset(m, meshPath);
                else AssetDatabase.AddObjectToAsset(m, meshPath);
                if (target == m) continue;
                foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh == m) f.sharedMesh = target;
                foreach (SkinnedMeshRenderer r in root.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.sharedMesh == m) r.sharedMesh = target;
            }
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/{name}.prefab");
            Object.DestroyImmediate(root);
            int tris = meshes.Sum(m => m == null ? 0 : (int)(m.triangles.Length / 3));
            Debug.Log($"[Models] {name}: {meshes.Count} meshes, {tris} triangles.");
        }

        internal static Material SaveMaterial(GltfModel.MaterialInfo info, string folder, string name, Color tint, float smoothness, float? metallic = null)
        {
            string dir = $"{Output}/{folder}";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", info.color * tint);
            mat.SetTexture("_BaseMap", SavePicture(info.baseColor, $"{dir}/{name}_Color", TextureImporterType.Default, true));
            Texture2D normal = SavePicture(info.normal, $"{dir}/{name}_Normal", TextureImporterType.NormalMap, false);
            mat.SetTexture("_BumpMap", normal);
            CoreUtils.SetKeyword(mat, "_NORMALMAP", normal != null);
            Texture2D mask = info.metalRough != null ? SaveMask(info, $"{dir}/{name}_Mask.png", metallic) : null;
            mat.SetTexture("_MetallicGlossMap", mask);
            CoreUtils.SetKeyword(mat, "_METALLICSPECGLOSSMAP", mask != null);
            mat.SetFloat("_Metallic", metallic ?? (mask != null ? 1f : info.metallic));
            mat.SetFloat("_Smoothness", mask != null ? smoothness : Mathf.Clamp(1f - info.roughness, 0.1f, 0.6f) * smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D SavePicture(byte[] data, string pathNoExtension, TextureImporterType type, bool srgb)
        {
            if (data == null) return null;
            string path = pathNoExtension + (data[0] == 0x89 ? ".png" : ".jpg");
            File.WriteAllBytes(path, data);
            return Configure(path, type, srgb);
        }

        /// <summary>glTF keeps roughness in green and metal in blue; URP wants metal in red and smoothness in alpha.</summary>
        private static Texture2D SaveMask(GltfModel.MaterialInfo info, string path, float? metallic)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            src.LoadImage(info.metalRough);
            Color32[] px = src.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                byte metal = (byte)(metallic.HasValue ? metallic.Value * 255f : px[i].b * info.metallic);
                byte smooth = (byte)(255f - px[i].g * info.roughness);
                px[i] = new Color32(metal, metal, metal, smooth);
            }
            var dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
            dst.SetPixels32(px);
            File.WriteAllBytes(path, dst.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);
            return Configure(path, TextureImporterType.Default, false);
        }

        /// <summary>Furniture is seen from further away than a gun in the hands, so it gets smaller pictures.</summary>
        internal static int PictureSize = 2048;
        internal static TextureImporterCompression PictureQuality = TextureImporterCompression.CompressedHQ;

        private static Texture2D Configure(string path, TextureImporterType type, bool srgb)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = PictureSize;
            importer.anisoLevel = PictureSize > 1024 ? 8 : 4;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = false;
            importer.textureCompression = PictureQuality;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
