using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>Bodies found in the levels: the worker model from phase 18, posed bone by bone and baked into plain meshes.</summary>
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
            Bake("Lying", b =>
            {
                b.Turn("Hips", Quaternion.Euler(90f, 0f, 0f));
                b.Aim("Head", "HeadTop_End", new Vector3(0.35f, 0.1f, 1f));
                b.Aim("LeftUpLeg", "LeftLeg", new Vector3(-0.15f, 0f, -1f)); b.Aim("LeftLeg", "LeftFoot", new Vector3(0f, 0f, -1f)); b.Aim("LeftFoot", "LeftToeBase", new Vector3(-0.6f, -0.3f, -0.7f));
                b.Aim("RightUpLeg", "RightLeg", new Vector3(0.75f, 0f, -0.5f)); b.Aim("RightLeg", "RightFoot", new Vector3(-0.15f, 0f, -1f)); b.Aim("RightFoot", "RightToeBase", new Vector3(0.7f, -0.25f, -0.6f));
                b.Aim("LeftArm", "LeftForeArm", new Vector3(-0.6f, -0.05f, 0.9f)); b.Aim("LeftForeArm", "LeftHand", new Vector3(0.1f, -0.05f, 1f)); b.Aim("LeftHand", "LeftHandMiddle1", new Vector3(0.1f, 0f, 1f));
                b.Aim("RightArm", "RightForeArm", new Vector3(0.95f, -0.05f, -0.3f)); b.Aim("RightForeArm", "RightHand", new Vector3(0.35f, -0.05f, -0.9f)); b.Aim("RightHand", "RightHandMiddle1", new Vector3(0.2f, 0f, -1f));
            });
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
            System.IO.File.WriteAllText(stamp, Version.ToString());
        }

        private sealed class Bones
        {
            public Dictionary<string, Transform> all;

            /// <summary>Turns a bone so that it points at its child in the given direction.</summary>
            public void Aim(string bone, string child, Vector3 direction)
            {
                Transform b = all[bone];
                b.rotation = Quaternion.FromToRotation(all[child].position - b.position, direction) * b.rotation;
            }

            public void Turn(string bone, Quaternion by) => all[bone].rotation = by * all[bone].rotation;
        }

        /// <summary>F_Dead... is the mine worker, F_Officer... the armed policeman.</summary>
        private static void Bake(string name, System.Action<Bones> pose)
        {
            GameObject worker = Phase9MonsterBuilder.MakeSoldier();
            Bake("F_Dead" + name, worker, worker.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToArray(), pose);
            GameObject officer = Phase9MonsterBuilder.MakeOfficer();
            Bake("F_Officer" + name, officer, officer.GetComponentsInChildren<SkinnedMeshRenderer>(true), pose);
            GameObject soldier = Phase9MonsterBuilder.MakeSoldier();
            Bake("F_Soldier" + name, soldier, soldier.GetComponentsInChildren<SkinnedMeshRenderer>(true), pose);
        }

        private static void Bake(string name, GameObject body, SkinnedMeshRenderer[] skins, System.Action<Bones> pose)
        {
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var bones = new Bones { all = new Dictionary<string, Transform>() };
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) bones.all[t.name.Substring(t.name.IndexOf(':') + 1)] = t;
            if(!name.StartsWith("F_Officer")){Outfit.Dress(body,name.StartsWith("F_Dead")?"Miner":"Army",name,true); skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);}
            pose(bones);
            // Other legs than the worker's: no foot may hang lower than what they sit on.
            if (name == "F_SoldierSitting")
                foreach (string side in new[] { "Left", "Right" })
                    for (int i = 0; i < 40 && bones.all[side + "Foot"].position.y < bones.all["Hips"].position.y - 0.03f; i++) bones.Turn(side + "UpLeg", Quaternion.Euler(-2f, 0f, 0f));
            var root = new GameObject(name);
            var meshes = new List<Mesh>();
            foreach (SkinnedMeshRenderer skin in skins)
            {
                var mesh = new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                if(skin.name.EndsWith(" uniform")){
                    var src=skin.sharedMesh;
                    var bp=src.bindposes;
                    var poseMatrices=skin.bones.Select((t,i)=>skin.transform.worldToLocalMatrix*t.localToWorldMatrix*bp[i]).ToArray();
                    var w=src.boneWeights;var xyz=src.vertices;var norms=src.normals;
                    for(int j=0;j<xyz.Length;j++){
                        var mat=poseMatrices[w[j].boneIndex0];
                        xyz[j]=mat.MultiplyPoint3x4(xyz[j]); norms[j]=mat.MultiplyVector(norms[j]).normalized;
                    }
                    mesh.vertices=xyz;mesh.normals=norms;mesh.uv=src.uv;mesh.subMeshCount=src.subMeshCount;
                    for(int k=0;k<src.subMeshCount;k++) mesh.SetTriangles(src.GetTriangles(k),k);
                }else skin.BakeMesh(mesh,true);
                mesh.name = skin.name.EndsWith(" uniform")?"FieldKit":"Body"+meshes.Count;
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
            // To the floor, middle at the origin.
            float low = meshes.Min(m => m.vertices.Min(p => p.y)) + 0.02f;
            Vector3 hips = bones.all["Hips"].position;
            foreach (Mesh mesh in meshes)
            {
                mesh.vertices = mesh.vertices.Select(p => p - new Vector3(hips.x, low, hips.z)).ToArray();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
            }
            foreach(var t in body.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("PPE_")).ToArray()){
                t.SetParent(root.transform,true);
                t.position-=new Vector3(hips.x,low,hips.z);
            }
            Object.DestroyImmediate(body);
            ArtImporter.Save(root, name, meshes);
        }

        public static void Photos()
        {
            Make();
            foreach (string name in new[] { "F_DeadSitting", "F_SoldierSitting", "F_SoldierLying", "F_SoldierFallen" })
                foreach (float yaw in new[] { 40f, 130f })
                    using (var stage = new ModelPhotos.Stage(700, 500))
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(ArtImporter.Prefab(name), stage.Scene);
                        go.transform.rotation = Quaternion.Euler(0f, yaw + 100f, 0f);
                        stage.Camera.transform.position = new Vector3(0f, 1.5f, -2.2f);
                        stage.Camera.transform.LookAt(new Vector3(0f, 0.35f, 0f));
                        stage.Camera.fieldOfView = 50f;
                        stage.Save(name + yaw);
                    }
        }
    }
}

