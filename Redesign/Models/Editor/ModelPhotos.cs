using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Takes pictures of prefabs in a separate preview scene (nothing in the open scene is touched),
    /// so a model or a first-person pose can be checked without playing. Pictures go to Temp/Photos.
    /// </summary>
    public static class ModelPhotos
    {
        public const string Folder = "../QA/Studio";

        public static void Models()
        {
            foreach (string name in new[] { "Pistol", "Shotgun", "Revolver", "SMG", "FlareGun", "FireAxe", "Pipe", "Arms", "Body" })
            {
                GameObject prefab = ArtImporter.Prefab(name);
                if (prefab == null) continue;
                Shoot(prefab, $"{name}_side", Vector3.left);     // seen from the gun's left... looking along +x
                Shoot(prefab, $"{name}_quarter", new Vector3(0.7f, -0.45f, 0.7f));
            }
        }

        /// <summary>The player from the front, the side and behind.</summary>
        public static void Player()
        {
            Shoot(ArtImporter.Prefab("Body"), "Player_1front", Vector3.back, true);
            Shoot(ArtImporter.Prefab("Body"), "Player_2quarter", new Vector3(0.7f, -0.2f, -0.7f), true);
            Shoot(ArtImporter.Prefab("Body"), "Player_3seen", new Vector3(0f, -0.8f, 0.4f));
            Shoot(ArtImporter.Prefab("Arms"), "Player_4arms", new Vector3(0f, -1f, 0.02f));
        }

        private static readonly string[] AllWeapons = { "Pistol", "Shotgun", "Pipe", "Revolver", "SMG", "FlareGun", "FireAxe", "Rifle" };

        /// <summary>Every weapon as the player sees it: at the hip, aiming and during a reload.</summary>
        public static void Hands()
        {
            ArtImporter.Import();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (string name in AllWeapons)
                using (var stage = new Stage(960, 540))
                {
                    var weapon = new GameObject(name).transform;
                    SceneManager.MoveGameObjectToScene(weapon.gameObject, stage.Scene);
                    var model = new GameObject("Model").transform;
                    model.SetParent(weapon, false);
                    ViewModelKit.Spec spec = ViewModelKit.Build(name, model);
                    var rig = weapon.GetComponent<Weapons.WeaponRig>();
                    Transform cam = stage.Camera.transform;
                    stage.Camera.fieldOfView = 60f;
                    stage.Save(name + "_1hip");
                    if (spec.sightHeight > 0f)
                    {
                        foreach (float t in new[] { 0.16f, 0.62f, 0.86f })
                        {
                            model.localPosition = spec.rest + new Vector3(-0.05f, 0.035f, 0.03f);
                            model.localRotation = Quaternion.Euler(spec.euler) * Quaternion.Euler(-14f, 6f, -20f);
                            rig.Preview(t);
                            stage.Save(name + "_3reload" + Mathf.RoundToInt(t * 100f));
                        }
                        model.localPosition = new Vector3(0f, -spec.sightHeight, spec.rest.z - spec.aimPull);
                        model.localRotation = Quaternion.identity;
                        rig.Preview(-1f);
                        stage.Camera.fieldOfView = 45f;
                        stage.Save(name + "_2aim");
                        model.localPosition = spec.rest;
                        model.localRotation = Quaternion.Euler(spec.euler);
                        rig.Preview(-1f);
                    }
                    // From the left front, to judge the grips.
                    stage.Camera.fieldOfView = 30f;
                    cam.position = new Vector3(-0.75f, 0.15f, 0.75f);
                    cam.rotation = Quaternion.LookRotation(spec.rest + new Vector3(0f, 0f, 0.03f) - cam.position);
                    stage.Save(name + "_4left");
                }
            Debug.Log($"[Photos] {AllWeapons.Length} weapons in {watch.Elapsed.TotalSeconds:0.0} s");
        }

        /// <summary>Both melee weapons through both of their swings: Temp/Photos/Swing_...</summary>
        public static void Swings()
        {
            foreach (string name in new[] { "Pipe", "FireAxe" })
                using (var stage = new Stage(640, 360))
                {
                    var style = name == "Pipe" ? Weapons.MeleeStyle.OneHand : Weapons.MeleeStyle.TwoHands;
                    var grip = new Vector3(0f, name == "Pipe" ? -0.2f : 0.1f, 0f);
                    var weapon = new GameObject(name).transform;
                    SceneManager.MoveGameObjectToScene(weapon.gameObject, stage.Scene);
                    var model = new GameObject("Model").transform;
                    model.SetParent(weapon, false);
                    ViewModelKit.Build(name, model);
                    var rig = weapon.GetComponent<Weapons.WeaponRig>();
                    stage.Camera.fieldOfView = 60f;
                    stage.Save($"Swing_{name}_r");
                    for (int swing = 0; swing < 2; swing++)
                        for (int i = 0; i < 6; i++)
                        {
                            float t = new[] { 0.35f, 0.6f, 0.85f, 1f, 1.35f, 2f }[i];
                            Weapons.MeleeMotion.Evaluate(style, swing, t * 0.3f, 0.3f, 0.95f, false, grip, out Vector3 p, out Quaternion r);
                            model.SetLocalPositionAndRotation(p, r);
                            rig.Preview(-1f);
                            stage.Save($"Swing_{name}_{swing}{i}");
                        }
                }
        }

        /// <summary>Frames the whole model, looking along the given direction.</summary>
        private static void Shoot(GameObject prefab, string file, Vector3 look, bool whole = false)
        {
            using (var stage = new Stage(960, 540))
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stage.Scene);
                Bounds b = default;
                bool any = false;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    Bounds rb = r is SkinnedMeshRenderer s ? s.sharedMesh.bounds : r.bounds;
                    if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
                }
                if (whole) foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                look.Normalize();
                stage.Camera.orthographic = true;
                stage.Camera.orthographicSize = Mathf.Max(b.extents.y, Mathf.Max(b.extents.z, b.extents.x) * 9f / 16f) * 1.15f;
                stage.Camera.transform.SetPositionAndRotation(b.center - look * 5f, Quaternion.LookRotation(look));
                stage.Save(file);
            }
        }

        /// <summary>A throwaway scene with a camera and three lights.</summary>
        public sealed class Stage : System.IDisposable
        {
            public Scene Scene;
            public readonly Camera Camera;
            private readonly RenderTexture target;

            public Stage(int width, int height)
            {
                Scene = EditorSceneManager.NewPreviewScene();
                Camera = new GameObject("Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(Camera.gameObject, Scene);
                Camera.scene = Scene;
                Camera.clearFlags = CameraClearFlags.SolidColor;
                Camera.backgroundColor = new Color(0.2f, 0.21f, 0.23f);
                Camera.nearClipPlane = 0.01f;
                Camera.farClipPlane = 50f;
                Light(new Vector3(40f, 30f, 0f), 1.5f);
                Light(new Vector3(20f, -120f, 0f), 0.9f);
                Light(new Vector3(-50f, 90f, 0f), 0.5f);
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                Camera.targetTexture = target;
            }

            private void Light(Vector3 euler, float intensity)
            {
                var l = new GameObject("Light").AddComponent<Light>();
                SceneManager.MoveGameObjectToScene(l.gameObject, Scene);
                l.type = LightType.Directional;
                l.intensity = intensity;
                l.transform.rotation = Quaternion.Euler(euler);
            }

            public void Save(string file)
            {
                Directory.CreateDirectory(Folder);
                // Skinned meshes only follow their bones once per editor frame: draw a baked copy instead.
                var baked = new System.Collections.Generic.List<GameObject>();
                foreach (GameObject root in Scene.GetRootGameObjects())
                    foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if (skin.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                        var mesh = new Mesh();
                        skin.BakeMesh(mesh, true);
                        var copy = new GameObject("Baked", typeof(MeshFilter), typeof(MeshRenderer));
                        SceneManager.MoveGameObjectToScene(copy, Scene);
                        copy.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                        copy.transform.localScale = skin.transform.lossyScale;
                        copy.GetComponent<MeshFilter>().sharedMesh = mesh;
                        copy.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                        skin.forceRenderingOff = true;
                        baked.Add(copy);
                    }
                Camera.Render();
                RenderTexture old = RenderTexture.active;
                RenderTexture.active = target;
                var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                RenderTexture.active = old;
                File.WriteAllBytes($"{Folder}/{file}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                foreach (GameObject copy in baked)
                {
                    Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh);
                    Object.DestroyImmediate(copy);
                }
            }

            public void Dispose()
            {
                Camera.targetTexture = null;
                EditorSceneManager.ClosePreviewScene(Scene);
                Object.DestroyImmediate(target);
            }
        }
    }
}
