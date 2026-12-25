using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Dead monsters found in the levels: the mutants from phase 26 with their glow gone, posed bone by bone and baked into plain meshes. Also people for the scenes (Pose).</summary>
    public static class DeadWorker
    {
        private const int Version = 11;

        /// <summary>F_DeadSitting (back against something behind it, facing +z) and F_DeadLying (face down, head towards +z).</summary>
        internal static void Make()
        {
            string stamp = ArtImporter.Output + "/F_DeadSitting/version.txt";
            if (System.IO.File.Exists(stamp) && System.IO.File.ReadAllText(stamp) == Version.ToString()) return;
            Bake("Sitting", b =>
            {
                b.Aim("Hips", "Spine", new Vector3(0.05f, 0.93f, -0.3f));
                b.Aim("Spine1", "Spine2", new Vector3(0.12f, 0.95f, 0.1f));
                b.Aim("Spine2", "Neck", new Vector3(0.14f, 0.85f, 0.35f));
                b.Aim("Neck", "Head", new Vector3(0.25f, 0.6f, 0.7f));
                b.Aim("Head", "HeadTop_End", new Vector3(0.4f, 0.45f, 0.8f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.35f, 0.12f, 1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(-0.1f, -0.16f, 1f)); b.Aim("LeftFoot", "LeftToeBase", new Vector3(-0.5f, 0.75f, 0.3f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.3f, 0.62f, 0.9f)); b.Aim("RightLeg", "RightFoot", new Vector3(0.05f, -0.85f, 0.6f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0.3f, -0.1f, 1f));
                b.Aim("LeftArm", "LeftForeArm", new Vector3(-0.35f, -0.95f, 0.1f)); b.Aim("LeftForeArm", "LeftHand", new Vector3(-0.25f, -0.55f, 0.8f)); b.Aim("LeftHand", "LeftHandMiddle1", new Vector3(-0.2f, -0.1f, 1f));
                b.Aim("RightArm", "RightForeArm", new Vector3(0.25f, -0.9f, 0.35f)); b.Aim("RightForeArm", "RightHand", new Vector3(-0.55f, -0.25f, 0.8f)); b.Aim("RightHand", "RightHandMiddle1", new Vector3(-0.7f, -0.5f, 0.4f));
            });
            Bake("Lying", FaceDown);
            // Arms along the body: fits inside a locker, and falls out of it.
            Bake("Fallen", b =>
            {
                b.Turn("Hips", Quaternion.Euler(90f, 0f, 0f));
                b.Aim("Head", "HeadTop_End", new Vector3(-0.3f, 0.1f, 1f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.05f, 0f, -1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(0f, 0f, -1f)); b.Aim("LeftFoot", "LeftToeBase", new Vector3(-0.4f, -0.3f, -0.8f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.12f, 0f, -1f)); b.Aim("RightLeg", "RightFoot", new Vector3(-0.05f, 0f, -1f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0.4f, -0.3f, -0.8f));
                b.Aim("LeftArm", "LeftForeArm", new Vector3(-0.2f, -0.05f, -1f)); b.Aim("LeftForeArm", "LeftHand", new Vector3(0.15f, -0.05f, -1f)); b.Aim("LeftHand", "LeftHandMiddle1", new Vector3(0.1f, 0f, -1f));
                b.Aim("RightArm", "RightForeArm", new Vector3(0.25f, -0.05f, -0.95f)); b.Aim("RightForeArm", "RightHand", new Vector3(-0.1f, -0.05f, -1f)); b.Aim("RightHand", "RightHandMiddle1", new Vector3(0f, 0f, -1f));
            });
            // In a specimen tank: upright, drawn up, the arms close to the chest.
            GameObject specimen = Phase9MonsterBuilder.MakeDead("Howler");
            Bake("F_DeadFloating", specimen, specimen.GetComponentsInChildren<SkinnedMeshRenderer>(true), b =>
            {
                b.Aim("Spine1", "Spine2", new Vector3(0f, 0.95f, 0.2f)); b.Aim("Neck", "Head", new Vector3(0.1f, 0.7f, 0.6f)); b.Aim("Head", "HeadTop_End", new Vector3(0.2f, 0.7f, 0.7f));
                foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) })
                {
                    b.Aim(side + "Arm", side + "ForeArm", new Vector3(s * 0.12f, -1f, 0.15f)); b.Aim(side + "ForeArm", side + "Hand", new Vector3(-s * 0.35f, 0.25f * s, 0.8f)); b.Aim(side + "Hand", side + "HandMiddle1", new Vector3(-s * 0.3f, -0.7f, 0.5f));
                    b.Aim(side + "UpLeg", side + "Leg", new Vector3(s * 0.05f, -1f, 0.25f + 0.1f * s)); b.Aim(side + "Leg", side + "Foot", new Vector3(0f, -1f, -0.35f)); b.Aim(side + "Foot", side + "ToeBase", new Vector3(0f, -1f, 0.3f));
                }
            });
            // Alive, and standing quite still: they look into the cage as it goes by.
            foreach ((string name, string type, float tilt) in new[] { ("F_WatchMiner", "Stalker", 0.3f), ("F_WatchHowler", "Howler", -0.35f), ("F_WatchOfficer", "Infected", 0.12f) })
            {
                GameObject watcher = Phase9MonsterBuilder.MakeStanding(type);
                Bake(name, watcher, watcher.GetComponentsInChildren<SkinnedMeshRenderer>(true), b =>
                {
                    b.Aim("Spine", "Spine1", new Vector3(0f, 1f, 0.1f)); b.Aim("Neck", "Head", new Vector3(tilt * 0.4f, 0.8f, 0.45f)); b.Aim("Head", "HeadTop_End", new Vector3(tilt, 0.95f, 0.05f));
                    foreach ((string side, float s) in new[] { ("Left", -1f), ("Right", 1f) })
                    {
                        b.Aim(side + "Arm", side + "ForeArm", new Vector3(s * 0.2f, -1f, 0.02f)); b.Aim(side + "ForeArm", side + "Hand", new Vector3(s * 0.02f, -1f, 0.25f)); b.Aim(side + "Hand", side + "HandMiddle1", new Vector3(-s * 0.08f, -1f, 0.2f));
                        b.Aim(side + "UpLeg", side + "Leg", new Vector3(s * 0.1f, -1f, 0.03f)); b.Aim(side + "Leg", side + "Foot", new Vector3(s * 0.02f, -1f, -0.04f)); b.Aim(side + "Foot", side + "ToeBase", new Vector3(s * 0.25f, -0.55f, 1f));
                    }
                });
            }
            System.IO.File.WriteAllText(stamp, Version.ToString());
        }

        /// <summary>Fallen forward, one arm out.</summary>
        internal static void FaceDown(Bones b)
        {
            b.Turn("Hips", Quaternion.Euler(90f, 0f, 0f));
            b.Aim("Head", "HeadTop_End", new Vector3(0.35f, 0.1f, 1f));
            b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.15f, 0f, -1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(0f, 0f, -1f)); b.Aim("LeftFoot", "LeftToeBase", new Vector3(-0.6f, -0.3f, -0.7f));
            b.Aim("RightUpLeg", "RightLeg", new Vector3(0.75f, 0f, -0.5f)); b.Aim("RightLeg", "RightFoot", new Vector3(-0.15f, 0f, -1f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0.7f, -0.25f, -0.6f));
            b.Aim("LeftArm", "LeftForeArm", new Vector3(-0.6f, -0.05f, 0.9f)); b.Aim("LeftForeArm", "LeftHand", new Vector3(0.1f, -0.05f, 1f)); b.Aim("LeftHand", "LeftHandMiddle1", new Vector3(0.1f, 0f, 1f));
            b.Aim("RightArm", "RightForeArm", new Vector3(0.95f, -0.05f, -0.3f)); b.Aim("RightForeArm", "RightHand", new Vector3(0.35f, -0.05f, -0.9f)); b.Aim("RightHand", "RightHandMiddle1", new Vector3(0.2f, 0f, -1f));
        }

        internal sealed class Bones
        {
            public Dictionary<string, Transform> all;

            /// <summary>Turns a bone so that it points at its child in the given direction.</summary>
            public void Aim(string bone, string child, Vector3 direction)
            {
                if (!all.ContainsKey(bone) || !all.ContainsKey(child)) return; // not every monster has every bone
                Transform b = all[bone];
                b.rotation = Quaternion.FromToRotation(all[child].position - b.position, direction) * b.rotation;
            }

            public void Turn(string bone, Quaternion by) => all[bone].rotation = by * all[bone].rotation;

            /// <summary>Puts a hand somewhere: the elbow goes towards "elbow", the fingers and the palm face the given ways.</summary>
            public void Reach(string side, Vector3 hand, Vector3 elbow, Vector3 fingers, Vector3 palm, float curl = 8f)
            {
                Transform a = all[side + "Arm"], b = all[side + "ForeArm"], c = all[side + "Hand"];
                float upper = Vector3.Distance(a.position, b.position), lower = Vector3.Distance(b.position, c.position);
                Vector3 way = hand - a.position;
                float d = Mathf.Min(way.magnitude, (upper + lower) * 0.995f), along = (upper * upper - lower * lower + d * d) / (2f * d);
                way.Normalize();
                Vector3 bend = Vector3.ProjectOnPlane(elbow, way).normalized, at = a.position;
                Aim(side + "Arm", side + "ForeArm", way * along + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along)));
                Aim(side + "ForeArm", side + "Hand", at + way * d - b.position);
                Vector3 f = (all[side + "HandMiddle1"].position - c.position).normalized, across = all[side + "HandIndex1"].position - all[side + "HandPinky1"].position;
                Vector3 p = Vector3.Cross(f, across) * (side == "Right" ? 1f : -1f);
                c.rotation = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(Quaternion.LookRotation(f, p)) * c.rotation;
                // Bend the fingers towards the palm.
                Vector3 axis = Vector3.Cross(fingers, palm).normalized;
                foreach (string finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                    for (int i = 1; i <= 3; i++) if (all.ContainsKey(side + "Hand" + finger + i)) Turn(side + "Hand" + finger + i, Quaternion.AngleAxis(curl, axis));
            }
        }

        /// <summary>F_Dead... is a changed mine worker, F_Officer... a changed policeman, F_Soldier... a changed soldier.</summary>
        private static void Bake(string name, System.Action<Bones> pose)
        {
            foreach ((string who, string type) in new[] { ("F_Dead", name == "Lying" ? "Howler" : "Stalker"), ("F_Officer", "Infected"), ("F_Soldier", "Soldier") })
            {
                GameObject monster = Phase9MonsterBuilder.MakeDead(type);
                Bake(who + name, monster, monster.GetComponentsInChildren<SkinnedMeshRenderer>(true), pose);
            }
        }

        /// <summary>The worker in any pose, for the scenes. extra: things in the hands, placed while the bones are still there.</summary>
        internal static void Pose(string name, GameObject body, System.Action<Bones> pose, System.Action<Bones, Transform> extra = null)
        {
            SkinnedMeshRenderer[] skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Any(s => s.name == "Shadow")) skins = skins.Where(s => s.name == "Shadow").ToArray();
            Bake(name, body, skins, pose, extra);
        }

        private static void Bake(string name, GameObject body, SkinnedMeshRenderer[] skins, System.Action<Bones> pose, System.Action<Bones, Transform> extra = null)
        {
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var bones = new Bones { all = new Dictionary<string, Transform>() };
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) bones.all[t.name.Substring(t.name.IndexOf(':') + 1)] = t;
            pose(bones);
            // Other legs than the worker's: no foot may hang lower than what they sit on.
            if (name == "F_SoldierSitting" || name == "F_OfficerSitting")
                foreach (string side in new[] { "Left", "Right" })
                    for (int i = 0; i < 40 && bones.all[side + "Foot"].position.y < bones.all["Hips"].position.y - 0.03f; i++) bones.Turn(side + "UpLeg", Quaternion.Euler(-2f, 0f, 0f));
            var root = new GameObject(name);
            var meshes = new List<Mesh>();
            foreach (SkinnedMeshRenderer skin in skins)
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                mesh.name = "Body" + meshes.Count;
                Vector3[] v = mesh.vertices, n = mesh.normals;
                Matrix4x4 m = skin.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); n[i] = m.MultiplyVector(n[i]).normalized; }
                mesh.vertices = v;
                mesh.normals = n;
                meshes.Add(mesh);
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            }
            // Eyes and other small things that hang on a bone.
            foreach (MeshRenderer bit in body.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Eye_")))
            {
                Transform copy = Object.Instantiate(bit.gameObject, root.transform).transform;
                copy.name = bit.name;
                copy.SetPositionAndRotation(bit.transform.position, bit.transform.rotation);
                copy.localScale = bit.transform.lossyScale;
            }
            // To the floor, middle at the origin.
            float low = meshes.Min(m => m.vertices.Min(p => p.y)) + 0.02f;
            if (name.EndsWith("Lying") || name.EndsWith("Fallen") || name.EndsWith("Sitting"))
            {
                // A spine or a claw may go into the floor: the body itself has to lie on it.
                float[] all = meshes.SelectMany(m => m.vertices.Select(p => p.y)).OrderBy(y => y).ToArray();
                low = all[all.Length / 40] + 0.01f;
            }
            Debug.Log($"[Bodies] {name}: {meshes.Sum(m => m.triangles.Length / 3)} triangles.");
            Vector3 hips = bones.all["Hips"].position;
            foreach (Mesh mesh in meshes)
            {
                mesh.vertices = mesh.vertices.Select(p => p - new Vector3(hips.x, low, hips.z)).ToArray();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
            }
            Vector3 lift = new Vector3(hips.x, low, hips.z);
            foreach (Transform bit in root.transform) if (bit.name.StartsWith("Eye_")) bit.localPosition -= lift;
            foreach (string mark in new[] { "Head", "LeftHand", "RightHand", "LeftHandMiddle1", "RightHandMiddle1" })
            {
                if (!bones.all.ContainsKey(mark)) continue;
                Transform t = new GameObject("At_" + mark).transform;
                t.SetParent(root.transform, false);
                t.localPosition = bones.all[mark].position - lift;
            }
            if (extra != null)
            {
                var held = new GameObject("Held").transform;
                held.SetParent(root.transform, false);
                extra(bones, held);
                held.localPosition = -lift;
            }
            Object.DestroyImmediate(body);
            // A new file: over an old one with other triangles the editor goes on drawing the old shape.
            AssetDatabase.DeleteAsset($"{ArtImporter.Output}/{name}/{name}_Meshes.asset");
            ArtImporter.Save(root, name, meshes);
            // The new meshes have the old address, so the prefab looks unchanged and would keep pointing at nothing.
            AssetDatabase.ImportAsset($"{ArtImporter.Output}/{name}/{name}.prefab", ImportAssetOptions.ForceUpdate);
        }

        public static void Photos()
        {
            Make();
            foreach (string name in new[] { "F_WatchMiner", "F_WatchHowler", "F_WatchOfficer", "F_DeadSitting", "F_DeadLying", "F_DeadFallen", "F_DeadFloating", "F_SoldierSitting", "F_SoldierLying", "F_SoldierFallen", "F_OfficerSitting", "F_OfficerLying", "F_OfficerFallen" })
                foreach (float yaw in new[] { 40f, 130f })
                    using (var stage = new ModelPhotos.Stage(700, 500))
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(name), stage.Scene);
                        go.transform.rotation = Quaternion.Euler(0f, yaw + 100f, 0f);
                        stage.Camera.transform.position = new Vector3(0f, 1.5f, name.Contains("Watch") ? -3f : -2.2f);
                        stage.Camera.transform.LookAt(new Vector3(0f, name.Contains("Watch") ? 1f : 0.35f, 0f));
                        stage.Camera.fieldOfView = 50f;
                        stage.Save(name + yaw);
                    }
        }
    }
}
