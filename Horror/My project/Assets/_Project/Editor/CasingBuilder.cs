using System.IO;
using HorrorGame.Pooling;
using HorrorGame.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.EditorTools
{
    /// <summary>Makes the empty shells (one prefab per ammunition) and fits each gun with an ejection port.</summary>
    internal static class CasingBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Effects/";
        private const string MaterialDir = "Assets/_Project/Materials/ViewModels/";

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Port positions are in the gun's own space: +z along the barrel, +y up, metres.</summary>
        internal static void Fit(string weapon, GameObject holder, Transform gun)
        {
            PooledEffect prefab;
            Vector3 at, speed;
            CasingMoment moment = CasingMoment.OnShot;
            float delay = 0f;
            switch (weapon)
            {
                case "Pistol":
                    prefab = Shell("Casing_Pistol", 0.005f, 0.02f, "VM_Brass", null, "Casing_Small", 30);
                    at = V(0.016f, 0.066f, 0.045f); speed = V(1.6f, 1.7f, -0.35f);
                    break;
                case "SMG":
                    prefab = Shell("Casing_Pistol", 0.005f, 0.02f, "VM_Brass", null, "Casing_Small", 30);
                    at = V(0.024f, 0.056f, 0.06f); speed = V(2.1f, 1.3f, -0.2f);
                    break;
                case "Rifle":
                    prefab = Shell("Casing_Rifle", 0.0048f, 0.045f, "VM_Brass", null, "Casing_Large", 30);
                    at = V(0.03f, 0.045f, 0.15f); speed = V(2.4f, 1.2f, -0.5f);
                    break;
                case "Shotgun":
                    prefab = Shell("Casing_Shotgun", 0.0098f, 0.058f, "VM_ShellRed", "VM_Brass", "Casing_Shell", 14);
                    at = V(0.026f, 0.02f, 0.03f); speed = V(1.5f, 1.3f, -0.4f);
                    moment = CasingMoment.OnPump; delay = 0.25f;
                    break;
                case "Revolver":
                    prefab = Shell("Casing_Magnum", 0.0056f, 0.032f, "VM_Brass", null, "Casing_Large", 18);
                    at = V(-0.045f, 0f, -0.03f); speed = V(-0.25f, 0.15f, -0.45f);
                    moment = CasingMoment.OnReload; delay = 0.2f;
                    break;
                case "FlareGun":
                    prefab = Shell("Casing_Flare", 0.012f, 0.058f, "VM_ShellRed", "VM_Brass", "Casing_Shell", 14);
                    at = V(0f, 0.075f, 0.01f); speed = V(0.35f, 1.3f, -0.55f);
                    moment = CasingMoment.OnReload; delay = 0.2f;
                    break;
                default:
                    return; // the pipe and the axe
            }

            var port = new GameObject("EjectPort").transform;
            port.SetParent(gun, false);
            port.localPosition = at;
            var ejector = holder.GetComponent<CasingEjector>();
            if (ejector == null) ejector = holder.AddComponent<CasingEjector>();
            var so = new SerializedObject(ejector);
            so.FindProperty("casing").objectReferenceValue = prefab;
            so.FindProperty("port").objectReferenceValue = port;
            so.FindProperty("moment").intValue = (int)moment;
            so.FindProperty("delay").floatValue = delay;
            so.FindProperty("throwSpeed").vector3Value = speed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PooledEffect Shell(string name, float radius, float length, string body, string cap, string clip, int most)
        {
            string path = PrefabDir + name + ".prefab";
            var go = new GameObject(name);
            // A brass cap at the back of paper shells; a thin rim on metal ones.
            float capLength = cap != null ? length * 0.24f : length * 0.07f;
            Cylinder(go.transform, V(0f, 0f, capLength * 0.5f), radius, length - capLength, body);
            Cylinder(go.transform, V(0f, 0f, (capLength - length) * 0.5f), radius * 1.09f, capLength, cap ?? body);
            Cylinder(go.transform, V(0f, 0f, length * 0.5f), radius * 0.8f, 0.0008f, "VM_Hole"); // the open end

            var sound = go.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.minDistance = 1f;
            sound.maxDistance = 12f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.volume = 0.55f;

            var pooled = new SerializedObject(go.AddComponent<PooledEffect>());
            pooled.FindProperty("lifetime").floatValue = 25f;
            pooled.FindProperty("maxActive").intValue = most;
            pooled.ApplyModifiedPropertiesWithoutUndo();

            var casing = new SerializedObject(go.AddComponent<Casing>());
            casing.FindProperty("radius").floatValue = radius;
            casing.FindProperty("bounceClip").objectReferenceValue = WeaponSounds.Load(clip);
            casing.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(PrefabDir);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved.GetComponent<PooledEffect>();
        }

        private static void Cylinder(Transform parent, Vector3 at, float radius, float length, string material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = V(radius * 2f, length * 0.5f, radius * 2f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + material + ".mat");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.renderingLayerMask = 1u | WeaponArt.ViewLayer; // lit with the gun while it is close
        }
    }
}
